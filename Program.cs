using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var tenants = builder.Configuration.GetSection("Tenants").GetChildren()
    .ToDictionary(c => c.Key, c => c.Value ?? "");
if (tenants.Count == 0 || tenants.Values.Any(k => k.Length < 24) || tenants.Values.Distinct().Count() != tenants.Count)
    throw new InvalidOperationException("Set a unique Tenants__<name> key per workspace (24+ characters).");
builder.Services.AddDbContext<Pipeline>(options =>
{
    var server = builder.Configuration["CRM_SQLSERVER"];
    if (server is null)
        options.UseSqlite(builder.Configuration["CRM_SQLITE"] ?? "Data Source=pipeline.db");
    else
        options.UseSqlServer(server);
});
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<Pipeline>().Database.EnsureCreated();

app.UseDefaultFiles();
app.UseStaticFiles();
app.Use(async (ctx, next) =>
{
    var key = Encoding.UTF8.GetBytes(ctx.Request.Headers["X-Workspace-Key"].ToString());
    var tenant = tenants.FirstOrDefault(t => CryptographicOperations.FixedTimeEquals(key, Encoding.UTF8.GetBytes(t.Value))).Key;
    if (tenant is null)
    {
        ctx.Response.StatusCode = 401;
        return;
    }
    ctx.Items["tenant"] = tenant;
    await next();
});
app.MapGet("/deals", (HttpContext ctx, Pipeline db) =>
    db.Deals.Where(d => d.Tenant == (string)ctx.Items["tenant"]!).OrderBy(d => d.Company).ToListAsync());
app.MapPost("/deals", async (NewDeal input, HttpContext ctx, Pipeline db) =>
{
    if (string.IsNullOrWhiteSpace(input.Company) || input.Company.Length > 100 || input.Cents is <= 0 or > 100000000000)
        return Results.BadRequest();
    var deal = new Deal { Tenant = (string)ctx.Items["tenant"]!, Company = input.Company.Trim(), Cents = input.Cents };
    db.Deals.Add(deal);
    await db.SaveChangesAsync();
    return Results.Created("/deals/" + deal.Id, deal);
});
app.MapPut("/deals/{id:guid}", async (Guid id, Change input, HttpContext ctx, Pipeline db) =>
{
    var tenant = (string)ctx.Items["tenant"]!;
    var deal = await db.Deals.SingleOrDefaultAsync(d => d.Id == id && d.Tenant == tenant);
    if (deal is null) return Results.NotFound();
    if (input.Version != deal.Version || deal.Stage != "Open") return Results.Conflict();
    if (input.Stage is not ("Won" or "Lost")) return Results.BadRequest();
    deal.Stage = input.Stage;
    deal.Version++;
    db.History.Add(new Audit { Tenant = tenant, DealId = id, Stage = input.Stage });
    try { await db.SaveChangesAsync(); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict(); }
    return Results.Ok(deal);
});
app.MapGet("/history", (HttpContext ctx, Pipeline db) =>
    db.History.Where(h => h.Tenant == (string)ctx.Items["tenant"]!).OrderByDescending(h => h.Id).ToListAsync());
app.Run();
