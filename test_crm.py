import json
import os
import secrets
import subprocess
import tempfile
import time
from urllib.request import urlopen, Request
from urllib.error import HTTPError

keys = [secrets.token_hex(24) for _ in range(2)]


def call(path, tenant=0, method="GET", body=None, status=200):
    req = Request("http://127.0.0.1:5097/"+path, method=method,
                  headers={"X-Workspace-Key":keys[tenant],"Content-Type":"application/json"},
                  data=json.dumps(body).encode() if body else None)
    try:
        with urlopen(req, timeout=4) as response:
            assert response.status == status
            return json.load(response)
    except HTTPError as error:
        assert error.code == status, error.code


with tempfile.TemporaryDirectory() as tmp:
    env = dict(os.environ, Tenants__a=keys[0], Tenants__b=keys[1], CRM_SQLITE=f"Data Source={tmp}/test.db")
    env.pop("CRM_SQLSERVER", None)
    server = subprocess.Popen(["dotnet","bin/Debug/net10.0/enterprise-crm.dll","--urls","http://127.0.0.1:5097"],env=env)
    try:
        for _ in range(45):
            if server.poll() is not None:
                raise RuntimeError("Startup failed")
            try:
                call("deals")
                break
            except OSError:
                time.sleep(.5)
        deal = call("deals",0,"POST",{"company":"Example","cents":500},201)
        assert call("deals",1) == []
        path = "deals/"+deal["id"]
        change = {"stage":"Won","version":1}
        call(path,1,"PUT",change,404)
        call(path,0,"PUT",change)
        call(path,0,"PUT",change,409)
        assert len(call("history")) == 1 and call("history",1) == []
        print("Verified isolation, stale writes and audit history")
    finally:
        server.terminate()
        server.wait(timeout=10)
