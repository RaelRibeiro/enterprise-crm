import React, {useState} from 'https://esm.sh/react@19.1.0';
import {createRoot} from 'https://esm.sh/react-dom@19.1.0/client';
const h = React.createElement;

function Pipeline() {
  const [key,setKey] = useState('');
  const [deals,setDeals] = useState(null);
  const [message,setMessage] = useState('');
  const [busy,setBusy] = useState(false);
  async function run(method='GET',path='/deals',body) {
    setBusy(true);
    setMessage('');
    const headers = {'X-Workspace-Key':key,'Content-Type':'application/json'};
    try {
      if(method!=='GET') {
        const response=await fetch(path,{method,headers,body:JSON.stringify(body)});
        if(response.status===409) setMessage('This deal changed. The latest version is shown.');
        else if(!response.ok) throw Error('Unable to save this deal.');
      }
      const result=await fetch('/deals',{headers});
      if(!result.ok) throw Error('Check your workspace key.');
      setDeals(await result.json());
    } catch(error) {setMessage(error.message)}
    finally {setBusy(false)}
  }
  function add(e) {
    e.preventDefault();
    const form=new FormData(e.target);
    run('POST','/deals',{company:form.get('company'),cents:Math.round(Number(form.get('amount'))*100)});
  }
  return h('section',null,h('small',null,'ENTERPRISE CRM'),h('h1',null,'Sales pipeline'),
    h('output',null,message),
    deals===null?h('form',{onSubmit:e=>{e.preventDefault();run()}},
      h('input',{type:'password',placeholder:'Workspace key',required:true,onChange:e=>setKey(e.target.value)}),
      h('button',{disabled:busy},'Open workspace')):
    h('div',null,h('form',{onSubmit:add},
      h('input',{name:'company',placeholder:'Company',required:true,maxLength:100}),
      h('input',{name:'amount',placeholder:'Value in USD',type:'number',min:0.01,step:0.01,required:true}),
      h('button',{disabled:busy},'Add deal')),
      ...deals.map(d=>h('article',{key:d.id},h('strong',null,d.company),
        h('span',null,'$'+(d.cents/100).toFixed(2)),d.stage,
        ...(d.stage==='Open'?['Won','Lost'].map(stage=>h('button',{key:stage,disabled:busy,onClick:()=>run('PUT','/deals/'+d.id,{stage,version:d.version})},stage)):[])))));
}
createRoot(document.querySelector('#root')).render(h(Pipeline));
