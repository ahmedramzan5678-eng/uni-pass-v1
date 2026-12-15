const {spawn,spawnSync}=require('node:child_process'),fs=require('node:fs')
const device=['-s','emulator-5562']
const evidence=process.argv[2]
const mode=process.argv[3]
const roles=process.argv.slice(4)
const pool={}
const replacement='T3@q'+require('node:crypto').randomBytes(10).toString('hex')
const record=line=>{ console.log(line); fs.appendFileSync(evidence,line+'\n') }
function run(role,kind=mode){
 if(!/^(student|admin|teacher|librarian|security)$/.test(role))throw Error('role')
 record('Begin '+kind+' '+role)
 // Start one signed test. Never persist platform output or field values.
 return new Promise((resolve)=>{
 let output='',done=false,entered=false,saveCount=0
 const child=spawn('adb',[...device,'shell','am','instrument','-w','-e','mode',kind,'-e','role',role,'com.unipass.check/.Check'],{windowsHide:true})
 child.stdout.on('data',buf=>{
   output+=buf.toString()
   let lines=output.split('\n');output=lines.pop()
   for(const line of lines){
    const status=line.trim().match(/^INSTRUMENTATION_STATUS: result=(.*)$/)?.[1]
    if(!status)continue
    if(/^picker (CANCEL|CSV|PDF|XLSX)$/.test(status)){
      try{if(saveSynthetic(status.slice(7)))saveCount++}catch{record("Picker operation failed")}
      continue
    }
    if(mode==='fixtureAccounts'&&/^FIXTURE (primary|replacement|invitation)$/.test(status)){
     const val=status.endsWith('primary')?process.env.FIXTURE_PASS:status.endsWith('replacement')?replacement:process.env.FIXTURE_ACTIVATION
     if(!/^[A-Za-z0-9@!]{24,64}$/.test(val)){record('input unavailable');continue}
     const typed=spawnSync('adb',[...device,'shell','-T'],{input:"input text '"+val+"'\nexit\n",windowsHide:true,timeout:20000})
     if(typed.status!==0)record('input service failed')
    }else if(status==='INPUT'&&!entered){
     entered=true
     const value=mode==='invalid'?require('node:crypto').randomBytes(11).toString('hex'):mode.startsWith('fixture')?process.env.FIXTURE_PASS:pool[role]
     if(!/^[A-Za-z0-9@!]{10,64}$/.test(value)) {record('input unavailable');continue}
     const typed=spawnSync('adb',[...device,'shell','-T'],{input:"input text '"+value+"'\nexit\n",windowsHide:true,timeout:15000})
     if(typed.status!==0)record('input service failed')
    }else if(/^(?:PASS |FAIL |visible |restart |waiting for network|picker requested|backgrounded|COMPLETE)[a-zA-Z0-9 -]*$/.test(status)){
     record(status)
     if(status==='COMPLETE')done=kind!=='fixtureReports'||saveCount===4

    }
   }
 })
 child.on('close',()=>{record(done?'Completed '+role:'Incomplete '+role);resolve(done)})
 })
}
function saveSynthetic(kind){
 const runAdb=(...args)=>spawnSync('adb',[...device,...args],{encoding:'utf8',timeout:11000,windowsHide:true}).stdout||''
 const shell=(...args)=>runAdb('shell',...args)
 const pause=ms=>Atomics.wait(new Int32Array(new SharedArrayBuffer(4)),0,0,ms)
 const ext=kind==='CANCEL'?'csv':kind.toLowerCase()
 const mime={csv:'text/csv',pdf:'application/pdf',xlsx:'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'}[ext]
 for(let i=0;i<3;i++){
  pause(1400)
  const dump=runAdb('exec-out','uiautomator','dump','/dev/tty')
  const file=dump.match(/text="(UniPass-students-\d{4}-\d\d-\d\d[.](?:csv|pdf|xlsx))"[^>]*class="android.widget.EditText"/)?.[1]
  if(!file||!file.endsWith('.'+ext)||!dump.includes('documentsui'))continue
  record('Picker filename '+file)
  const intent=shell('dumpsys','activity','activities')
  if(intent.split('\n').some(l=>l.includes('CREATE_DOCUMENT')&&l.includes('typ='+mime)))record('Picker MIME '+mime)
  const dest='/sdcard/Download/'+file
  if(kind==='CANCEL'){
   shell('input','keyevent','KEYCODE_BACK')
   pause(1100)
   if(shell('dumpsys','window').split('\n').some(l=>l.includes('mCurrentFocus')&&l.includes('documentsui')))shell('input','keyevent','KEYCODE_BACK')
   pause(1200)
   if(!/^[0-9]+$/.test(shell('stat','-c','%s',dest).trim()))record('Cancelled without file');else throw Error('Unexpected cancellation output')
   return true
  }
  const match=dump.match(/text="(?:SAVE|Save)"[^>]+bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"/)
  if(!match)continue
  const [a,b,c,d]=match.slice(1).map(Number)
  shell('input','tap',String(Math.floor((a+c)/2)),String(Math.floor((b+d)/2)))
  record('Android picker selected '+kind)
  pause(1900)
  const size=shell('stat','-c','%s',dest).trim()
  if(/^[1-9]\d*$/.test(size)){record('Saved '+kind+' bytes '+size);return true}
  return false
 }
 record('No matching picker for '+kind)
}

async function start(){
 let failed=false
 if(mode==="fixtureDecisions"){
  for(const [role,name] of [['student','fixtureDecisions'],['teacher','fixtureDecisions'],['admin','fixtureDecisions'],['teacher','fixtureResults'],['student','fixtureResults'],['librarian','fixture']]){
    if(!await run(role,name))failed=true
  }
 }else for(const user of roles){if(!await run(user)){failed=true;if(mode!=='fixture')break}}
 if(mode==='fixture'){
  for(const [role,name] of [['security','fixtureFinish'],['student','fixtureFinish'],['admin','fixtureReports']]){
   if(!await run(role,name))failed=true
  }
 }
 process.exit(failed?1:0)
}
if(mode.startsWith('fixture')||mode==='invalid'||mode==='resume'||mode==='offline')start()
else{
 process.stdin.setRawMode(true);process.stdin.resume();process.stdin.setEncoding('utf8')
 let buffer=''
 console.log('SECURE_INPUT_READY')
 process.stdin.on('data',s=>{
  buffer+=s
  if(!/[\n\r]/.test(buffer))return
  const values=buffer.trim().split('|')
  if(values.length!==roles.length)process.exit(1)
  roles.forEach((role,i)=>pool[role]=values[i])
  buffer=''
  process.stdin.pause()
  start()
 })
}
