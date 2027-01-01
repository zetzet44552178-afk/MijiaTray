'use strict';
const el=id=>document.getElementById(id),tg=window.Telegram?.WebApp, mini=location.pathname.endsWith('mini.html');
let en=navigator.language.startsWith('en'),state,key=location.hash.slice(1),busy=false;
if(!mini){try{const storage=location.protocol==='https:'?localStorage:sessionStorage;if(key){storage.setItem('lamp',key);history.replaceState(null,'','./')}else key=storage.getItem('lamp')}catch{}}
function draw(){
 const words=en?['RU','Power on','Power off','Brightness','Temperature','Boost','Sleep · 30 min']:['EN','Включить','Выключить','Яркость','Температура','Яркий свет','Сон · 30 мин'];
 ['lang','on','off','brightLabel','tempLabel','boost','sleep'].forEach((id,i)=>el(id).textContent=words[i]);
 el('state').textContent=state?.online?(state.lit?(en?'Light on':'Свет включён'):(en?'Light off':'Свет выключен')):'Mijia Tray';
 el('foot').textContent=mini?(en?'Choose a command to send in Telegram':'Команда отправится в Telegram'):(en?'Private LAN · session access':'Домашняя сеть · доступ на один сеанс');
 const list=el('profiles');list.replaceChildren();
 (state?.profiles||(mini?['1','2','3','4']:[])).forEach((p,i)=>{const a=document.createElement('button');a.textContent=mini?(en?'Profile ':'Профиль ')+p:p;a.onclick=()=>send('profile '+(i+1));list.append(a)});
}
function levels(){el('valueB').textContent=el('bright').value+' %';el('valueT').textContent=el('ct').value+' K'}
let timer,queue=[];
async function send(cmd){
 if(mini){if(tg?.initDataUnsafe&&tg.platform!=='unknown')tg.sendData(cmd);else el('status').textContent='Open in Telegram';return}
 if(busy){if(cmd!=='status')queue.push(cmd);return}
 clearTimeout(timer);busy=true;
 try{
 const res=await fetch('lamp',{method:'POST',headers:{Authorization:'Bearer '+key},body:cmd,signal:AbortSignal.timeout(6000)});
 if(!res.ok)throw Error();
 state=await res.json();draw();
 el('status').textContent=state.online?(state.queued?'…':'Yeelight LAN'):(en?'Offline':'Нет связи');
 if(!document.querySelector('input:active')&&!queue.length){el('bright').value=state.br;el('ct').value=state.ct;levels()}
 }catch{el('status').textContent=en?'Check the connection and QR code':'Проверьте связь и QR-код'}
 finally{busy=false;if(queue.length)send(queue.shift());else timer=setTimeout(()=>send('status'),state?.queued?600:6000)}
}
el('lang').onclick=()=>{en=!en;draw()};
document.querySelectorAll('[data-do]').forEach(b=>b.onclick=()=>send(b.dataset.do));
for(const id of ['bright','ct']){el(id).oninput=levels;el(id).onchange=()=>send(id+' '+el(id).value)}
draw();if(mini)tg?.ready();else{send('status');if(isSecureContext&&'serviceWorker'in navigator)navigator.serviceWorker.register('./sw.js')}
