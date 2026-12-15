package com.unipass.check;
import android.app.*;
import android.content.*;
import android.os.*;
import android.view.*;
import android.webkit.WebView;
import android.widget.*;
import java.util.concurrent.*;

public final class Check extends Instrumentation {
 private String role,mode;
 private Activity activity;
 private WebView web;
 private String step="launch";
 public void onCreate(Bundle b){super.onCreate(b);role=b.getString("role");mode=b.getString("mode","read");start();}
 private void note(String msg){Bundle b=new Bundle();b.putString("result",msg);sendStatus(0,b);}
 private View find(View v,Class<?> cls){
  if(cls.isInstance(v))return v;
  if(v instanceof ViewGroup){ViewGroup g=(ViewGroup)v;for(int i=0;i<g.getChildCount();i++){View item=find(g.getChildAt(i),cls);if(item!=null)return item;}}
  return null;
 }
 private View get(Class<?> cls){return find(activity.getWindow().getDecorView(),cls);}
 private String js(String code) throws Exception {
  BlockingQueue<String> q=new ArrayBlockingQueue<>(1);
  runOnMainSync(()->{web=(WebView)get(WebView.class);
    if(web==null)q.add("null");else web.evaluateJavascript("(()=>{const el=x=>document.querySelector(x), has=x=>document.body.innerText.includes(x), press=x=>Array.from(document.querySelectorAll('button,[role=menuitem]')).find(y=>y.textContent.trim()===x)?.click();"+code+"})()",s->q.add(s==null?"null":s));});
  return q.poll(5,TimeUnit.SECONDS);
 }
 private void check(String label,String expression) throws Exception{
  step=label;
  for(int i=0;i<56;i++){if("true".equals(js("return !!("+expression+")"))){note("PASS "+label);return;}Thread.sleep(300);}
  throw new IllegalStateException();
 }
 private void open(String path)throws Exception{
  js("window.pendingCheckNavigation=true;location.assign('/"+role+"/"+path+"')");
  check(path,"!window.pendingCheckNavigation && location.pathname==='/"+role+"/"+path+"' && !!el('main h1,main h2') && !has('Access denied') && !has('Unable to connect')");
 }
 private void records(String path)throws Exception{open(path);check(path+" data","el('.portal')?.innerText.includes('result')");}
 private void signout()throws Exception{
  js("el('.avatar-btn').dispatchEvent(new PointerEvent('pointerdown',{bubbles:true,button:0,pointerType:'mouse'}))");
  check("profile menu","has('Sign out')");
  js("press('Sign out')");
  check("sign out","location.pathname==='/login' && el('#email') && !el('.metric')");
  js("history.back()");
  Thread.sleep(1100);
  check("no private view on back","!el('.metric') && !el('.avatar-btn')");
  if(mode.equals("read")&&role.equals("student")){
   sendKeyDownUpSync(KeyEvent.KEYCODE_BACK);
   Thread.sleep(1400);
   Intent back=getTargetContext().getPackageManager().getLaunchIntentForPackage("com.unipass.app");
   back.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK|Intent.FLAG_ACTIVITY_REORDER_TO_FRONT|Intent.FLAG_ACTIVITY_SINGLE_TOP);
   getTargetContext().startActivity(back);
   Thread.sleep(1300);
   check("native Back after logout","el('#email') && !el('.metric') && !el('.avatar-btn')");
  }
 }
 private void submit(String title,String json)throws Exception{
  step=title;
  String action=title.startsWith("student file")?"Submit complaint":(title.equals("teacher leave")||title.equals("student leave"))?"Apply for leave":title.equals("visitor")?"Register visitor":title.equals("catalogue")?"Add title":title.equals("administrator reply")?"Respond to complaint":title;
  if(!"true".equals(js("return el('.portal .operation form')?.getAttribute('aria-label')==='"+action+"'"))){
    js("let box=el('.operation select');box.value='"+action+"';box.dispatchEvent(new Event('change',{bubbles:true}))");
  }
  check("selected action","el('.portal .operation form')?.getAttribute('aria-label')==='"+action+"'");
  js("const ref=()=>el('.campus-rows li strong small').innerText.split('·').pop().trim();let f=el('.portal .operation form');for(let [k,v] of Object.entries("+json+")){let x=f.elements.namedItem(k);Object.getOwnPropertyDescriptor(Object.getPrototypeOf(x),'value').set.call(x,v); x.dispatchEvent(new Event('input',{bubbles:true}));x.dispatchEvent(new Event('change',{bubbles:true}));} f.requestSubmit()");
  check(title,"el('.receipt')?.innerText.includes('"+(title.equals("Request correction")?"submitted":"Saved")+"')");
 }
 private void field(String id,String kind,int size)throws Exception{
  check("masked input "+id,"el('#"+id+"')?.type==='password'");
  runOnMainSync(()->web.requestFocus());
  js("el('#"+id+"').focus();el('#"+id+"').scrollIntoView({block:'center',behavior:'instant'})");
  int[] offset=new int[2];
  runOnMainSync(()->web.getLocationOnScreen(offset));
  Thread.sleep(450);
  int cx=Integer.parseInt(js("let b=el('#"+id+"').getBoundingClientRect();return Math.round((b.left+b.width*.45)*devicePixelRatio)"))+offset[0];
  int cy=Integer.parseInt(js("let b=el('#"+id+"').getBoundingClientRect();return Math.round((b.top+b.height*.5)*devicePixelRatio)"))+offset[1];
  long tm=SystemClock.uptimeMillis();
  sendPointerSync(MotionEvent.obtain(tm,tm,MotionEvent.ACTION_DOWN,cx,cy,0));
  sendPointerSync(MotionEvent.obtain(tm,tm+60,MotionEvent.ACTION_UP,cx,cy,0));
  Thread.sleep(450);
  runOnMainSync(()->web.requestFocus());
  js("el('#"+id+"').focus()");
  check("field ready","document.activeElement===el('#"+id+"') && document.hasFocus() && !el('#"+id+"').value");
  note("FIXTURE "+kind);
  check("received "+id,"el('#"+id+"').value.length==="+size);
 }
 private void address(String user)throws Exception{
  js("let email=el('#email');Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(email,'"+user+"@example.invalid'); email.dispatchEvent(new Event('input',{bubbles:true}));");
 }
 private void temporaryAccounts()throws Exception{
  address("staff");field("password","primary",24);
  js("el('#password').form.requestSubmit()");
  check("inactive account refused","has('Sign-in failed') && !el('.avatar-btn')");
  js("location.assign('/activate')");
  check("activation form","el('#token') && el('#email')");
  address("activate");
  field("token","invitation",64);
  field("password","primary",24);
  field("confirm","primary",24);
  js("el('#password').form.requestSubmit()");
  check("activation accepted","location.pathname==='/login' && has('Account activated')");
  address("activate");field("password","primary",24);
  js("el('#password').form.requestSubmit()");
  check("activated student signed in","location.pathname==='/student/dashboard' && el('.metric')");
  open("account");
  js("Array.from(document.querySelectorAll('[role=tab]')).find(x=>x.textContent.includes('Account security')).click()");
  field("currentPassword","primary",24);
  field("password","replacement",24);
  field("confirm","replacement",24);
  js("el('#currentPassword').form.requestSubmit()");
  check("password change returned to sign in","location.pathname==='/login' && el('#email') && !el('.avatar-btn')");
  note("true".equals(js("return has('Password changed')"))?"PASS password confirmation visible":"visible sign in without confirmation");
  js("fetch('/api/auth/me').then(r=>window.verifyMe=r.status)");
  check("session invalid after password change","window.verifyMe===401");
  address("activate");field("password","primary",24);
  js("el('#password').form.requestSubmit()");
  check("old password refused","has('Sign-in failed') && !el('.avatar-btn')");
  js("location.reload()");
  Thread.sleep(1500);
  check("clean login form","el('#email') && !el('#password').value");
  address("activate");field("password","replacement",24);
  js("el('#password').form.requestSubmit()");
  check("replacement verified","location.pathname==='/student/dashboard' && el('.metric')");
  signout();
 }
 private void execute()throws Exception{
  Intent i=getTargetContext().getPackageManager().getLaunchIntentForPackage("com.unipass.app");
  i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
  activity=startActivitySync(i);
  runOnMainSync(()->{
   if(get(EditText.class)!=null){
    EditText address=(EditText)get(EditText.class);Button go=(Button)get(Button.class);
    address.setText("127.0.0.1");go.performClick();
    if(address.getError()!=null)note("PASS rejected loopback");
    address.setText("10.0.2.2");go.performClick();
   }
  });
  if(mode.equals("resume")){
   check("restart","el('.metric') || el('#email')");
   if("true".equals(js("return !!el('#email')"))){note("restart signed out");return;}
   note("restart authenticated");signout();return;
  }
  if(mode.equals("offline")){
   check("disconnected state","has('Check session') && !el('.metric') && !el('.avatar-btn')");
   note("waiting for network");
   for(int j=0;j<35;j++){
    js("fetch('/api/health/ready').then(r=>window.up=r.ok).catch(()=>{})");
    Thread.sleep(1500);if("true".equals(js("return window.up===true")))break;
   }
   js("press('Check session')");
   check("safe retry restored login","el('#email') && !el('.metric')");
   return;
  }
  check("login form","el('#email') && el('#password')");
  if(mode.equals("fixtureAccounts")){temporaryAccounts();return;}
  String domain=mode.startsWith("fixture")?"example.invalid":"unipass.test";
  js("let email=el('#email');Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(email,'"+role+"@"+domain+"'); email.dispatchEvent(new Event('input',{bubbles:true})); el('#password').focus()");
  check("password field ready","document.activeElement===el('#password') && el('#password').type==='password' && !el('#password').value");
  int[] offset=new int[2];
  runOnMainSync(()->{web.requestFocus();web.getLocationOnScreen(offset);});
  js("el('#password').scrollIntoView({block:'center',behavior:'instant'})");
  Thread.sleep(600);
  int cx=Integer.parseInt(js("let b=el('#password').getBoundingClientRect();return Math.round((b.left+b.width*.5)*devicePixelRatio)"))+offset[0];
  int cy=Integer.parseInt(js("let b=el('#password').getBoundingClientRect();return Math.round((b.top+b.height*.5)*devicePixelRatio)"))+offset[1];
  long tm=SystemClock.uptimeMillis();
  sendPointerSync(MotionEvent.obtain(tm,tm,MotionEvent.ACTION_DOWN,cx,cy,0));
  sendPointerSync(MotionEvent.obtain(tm,tm+60,MotionEvent.ACTION_UP,cx,cy,0));
  Thread.sleep(900);
  check("native input ready","document.activeElement===el('#password') && document.hasFocus() && el('#password').type==='password'");
  note("INPUT");
  check("input received",mode.startsWith("fixture")?"el('#password')?.value.length===24":"el('#password')?.value.length>9");
  Thread.sleep(900);
  js("el('#password').form.requestSubmit()");
  if(mode.equals("invalid")){
   check("invalid login rejected","el('[role=alert]') && !el('.metric') && !has('Unable to connect')");return;
  }
  check("dashboard","location.pathname==='/"+role+"/dashboard' && el('.metric') && el('.avatar-btn') && !has('Unable to connect')");
  check("mobile layout","document.documentElement.scrollWidth<=innerWidth+1");
  String name=role.equals("admin")?"Administrator":role.equals("security")?"Security Staff":role.substring(0,1).toUpperCase()+role.substring(1);
  check("official role","has('"+name+" dashboard')");
  if(mode.equals("lifecycle")){
   js("fetch('/api/portal/list/users').then(r=>window.testCode=r.status)");
   check("forbidden direct API","window.testCode===403");
   js("el('[aria-label=\"Use dark theme\"]')?.click()");
   check("dark theme","document.documentElement.classList.contains('dark')");
   open("profile");
   sendKeyDownUpSync(KeyEvent.KEYCODE_BACK);
   check("native route back","el('.metric')");
   getUiAutomation().performGlobalAction(android.accessibilityservice.AccessibilityService.GLOBAL_ACTION_HOME);
   Thread.sleep(2200);
   note("backgrounded");
   i.addFlags(Intent.FLAG_ACTIVITY_REORDER_TO_FRONT|Intent.FLAG_ACTIVITY_SINGLE_TOP);
   getTargetContext().startActivity(i);
   Thread.sleep(1500);
   check("session after foreground","el('.metric') && has('Student dashboard')");
   js("el('[aria-label=\"Use light theme\"]')?.click()");
   check("light theme","!document.documentElement.classList.contains('dark')");
   // End this session on the server through its normal CSRF-protected contract.
   js("fetch('/api/auth/csrf').then(r=>r.json()).then(x=>fetch('/api/auth/logout',{method:'POST',headers:{'X-CSRF-TOKEN':x.requestToken}})).then(r=>window.signedOut=r.ok)");
   check("server ended session","window.signedOut===true");
   js("document.dispatchEvent(new Event('visibilitychange'))");
   check("expired session isolated","location.pathname==='/session-expired' && !el('.avatar-btn') && !el('.metric')");
   js("fetch('/api/auth/me').then(r=>window.anon=r.status)");
   check("anonymous API rejected","window.anon===401");
   return;
  }
  if(mode.equals("hold"))return;
  if(mode.equals("quick")){signout();return;}
  if(mode.equals("fixtureReports")){
   for(String fmt:new String[]{"CANCEL","CSV","PDF","XLSX"}){
    records("reports");
    js("let box=Array.from(document.querySelectorAll('label')).find(n=>n.innerText.includes('Record type')).querySelector('select');box.value='students';box.dispatchEvent(new Event('change',{bubbles:true}))");
    check("five authorized students","document.querySelectorAll('.campus-rows li').length===5 && has('DEMO-S01') && has('DEMO-S05')");
    WebView prior=web;
    js("press('Export filtered "+(fmt.equals("CANCEL")?"CSV":fmt)+"')");
    note("picker "+fmt);
    step="return from picker "+fmt;
    for(int j=0;j<160;j++){
     Thread.sleep(320);
     runOnMainSync(()->web=(WebView)get(WebView.class));
     if(web!=null && web!=prior)break;
    }
    if(web==prior || web==null)throw new IllegalStateException();
    check("restored after "+fmt,"el('.avatar-btn') && el('.metric')");
   }
   signout();return;
  }
  if(mode.equals("fixtureResume")){
   WebView before=web;
   final boolean[] hidden={false};
   getUiAutomation().performGlobalAction(android.accessibilityservice.AccessibilityService.GLOBAL_ACTION_HOME);
   Thread.sleep(2000);
   runOnMainSync(()->hidden[0]=!before.isShown() && before.getVisibility()==View.INVISIBLE);
   if(!hidden[0])throw new IllegalStateException();
   note("PASS previous view hidden while backgrounded");
   i.addFlags(Intent.FLAG_ACTIVITY_REORDER_TO_FRONT|Intent.FLAG_ACTIVITY_SINGLE_TOP);
   getTargetContext().startActivity(i);
   step="fresh view";
   for(int j=0;j<90;j++){
    Thread.sleep(100);runOnMainSync(()->web=(WebView)get(WebView.class));
    if(web!=null && web!=before)break;
   }
   if(web==null||web==before||before.getParent()!=null)throw new IllegalStateException();
   note("PASS old private view detached before restoration");
   check("awaiting session validation","document.readyState!=='loading' && el('#root') && !el('.metric') && !el('.avatar-btn')");
   for(int j=0;j<8;j++){
    if(!"true".equals(js("return !el('.metric') && !el('.avatar-btn') && !el('main h1')")))throw new IllegalStateException();
    Thread.sleep(120);
   }
   note("PASS no private nodes during delayed session validation");
   check("authenticated foreground","el('.metric') && has('Student dashboard')");
   signout();return;
  }
  if(mode.startsWith("fixture")){fixture();signout();return;}
  if(role.equals("admin")){
    js("el('[aria-label=\"Open navigation\"]').click()");
    check("navigation dialog","el('[role=dialog]')");
    sendKeyDownUpSync(KeyEvent.KEYCODE_BACK);
    check("native back dismiss","!el('[role=dialog]')");
    records("users");records("students");records("teachers");records("timetable");records("audit");records("reports");
  }
  if(role.equals("student")){open("profile");open("timetable");open("attendance");records("library");records("complaints");records("leave");}
  if(role.equals("teacher")){open("profile");open("timetable");open("attendance");records("leave");}
  if(role.equals("security")){records("registration");records("entry");records("visitors");open("attendance");}
  if(role.equals("librarian")){records("books");records("inventory");records("borrowing");records("returns");}
  records("notifications");
  js("location.assign('/"+(role.equals("admin")?"student":"admin")+"/dashboard')");
  check("cross-role denied","location.pathname==='/403' && has('Access denied') && !el('.metric')");
  js("document.querySelector('a[href$=\"/dashboard\"]')?.click()");
  if(!"true".equals(js("return !!el('.avatar-btn')")))js("location.assign('/"+role+"/dashboard')");
  check("return to authorized view","el('.avatar-btn')");
  signout();
 }
 private int unreadCount()throws Exception{
  if(!"true".equals(js("return location.pathname==='/"+role+"/dashboard'")))open("dashboard");
  String lookup="Array.from(document.querySelectorAll('.metric')).find(x=>x.innerText.includes('Unread notifications'))?.querySelector('strong')";
  check("unread dashboard metric",lookup);
  step="dashboard integer";
  int count=Integer.parseInt(js("return Number("+lookup+".textContent)"));
  js("fetch('/api/portal/list/notifications?status=Unread').then(r=>r.json()).then(r=>window.unreadTotal=r.total)");
  check("unread total matched inbox","window.unreadTotal==="+count);
  return count;
 }
 private void readLeaveNotice()throws Exception{
  int before=unreadCount();
  if(before<1)throw new IllegalStateException();
  records("notifications");
  String leave="Array.from(document.querySelectorAll('.campus-rows li')).find(n=>n.innerText.includes('Leave request')&&n.innerText.includes('Approved'))";
  check("leave notice",leave);
  js(leave+".querySelector('a[href*=message]').click()");
  check("leave detail","has('Open related record')");
  js("press('Open related record')");
  check("leave record authorized","el('.inbox-detail')?.innerText.includes('Mobile request') || el('.inbox-detail')?.innerText.includes('Personal') || el('.inbox-detail')?.innerText.includes('Annual')");
  records("notifications");
  js("Array.from("+leave+".querySelectorAll('button')).find(b=>b.textContent.includes('Use reference')).click()");
  check("message selected","el('.operation form input[name=id]')?.value");
  submit("Mark as read","{}");
  records("notifications");
  check("updated message status",leave+"?.innerText.includes('Status · Read')");
  if(unreadCount()!=before-1)throw new IllegalStateException();
  note("PASS unread count decreased by one");
 }
 private void administerFixture()throws Exception{
  records("timetable");
  submit("Add room","{name:'Mobile trial classroom'}");
  records("timetable");
  js("let box=Array.from(document.querySelectorAll('label')).find(n=>n.innerText.includes('Record type')).querySelector('select');box.value='rooms';box.dispatchEvent(new Event('change',{bubbles:true}))");
  check("saved classroom","has('Mobile trial classroom')");
  records("users");
  String staff="Array.from(document.querySelectorAll('.campus-rows li')).find(n=>n.innerText.includes('staff@example.invalid'))";
  check("disposable staff row",staff);
  js(staff+".querySelector('a[href*=users]').click()");
  check("disposable account details","Array.from(document.querySelectorAll('dd')).some(d=>d.textContent==='staff@example.invalid')&&has('Deactivate account')");
  js("press('Deactivate account')");
  check("deactivation dialog","has('Confirm')");
  js("press('Confirm')");
  check("deactivated in portal","has('Account deactivated.')");
  records("users");
  check("deactivation stored",staff+"?.innerText.includes('Status · Inactive')");
 }
 private void fixture()throws Exception{
  if(mode.equals("fixtureDecisions")){
   if(role.equals("student")||role.equals("teacher")){
    records("leave");
    submit(role+" leave",role.equals("student")?"{kind:'Personal',start:'2031-02-10',end:'2031-02-11',reason:'Mobile request'}":"{kind:'Annual',start:'2031-02-12',end:'2031-02-13',reason:'Mobile request'}");
    records("leave");check("pending leave","has('Pending')");
    if(role.equals("teacher")){records("attendance");submit("Request correction","{id:ref(),status:'Late',reason:'Test review'}");}
   }else if(role.equals("admin")){
    for(String user:new String[]{"student","teacher"}){
     if(user.equals("student"))records("leave");
     check(user+" request available","Array.from(document.querySelectorAll('.campus-rows li')).some(n=>n.innerText.includes('"+user+"@example.invalid') && n.innerText.includes('Pending'))");
     String ref=js("return Array.from(document.querySelectorAll('.campus-rows li')).find(n=>n.innerText.includes('"+user+"@example.invalid')).querySelector('strong small').innerText.split('·').pop().trim()");
     if(!ref.replace(String.valueOf((char)34),"").matches("[0-9]+"))throw new IllegalStateException();
     submit("Review leave","{id:"+ref+",status:'Approved',decision:'Verified in mobile lab'}");
     records("leave");check(user+" leave approved","Array.from(document.querySelectorAll('.campus-rows li')).some(n=>n.innerText.includes('"+user+"@example.invalid') && n.innerText.includes('Approved'))");
    }
    records("attendance");submit("Review correction","{id:ref(),status:'Approved',decision:'Test reviewed'}");records("attendance");check("approved correction","has('Approved')");
    administerFixture();
   }
   return;
  }
  if(mode.equals("fixtureResults")){
   readLeaveNotice();
   records("leave");check("personal leave decision","has('Approved')");
   records("attendance");check("approved mark","has('Late')");
   if(role.equals("teacher")){
    js("let box=Array.from(document.querySelectorAll('label')).find(n=>n.innerText.includes('Record type')).querySelector('select');box.value='corrections';box.dispatchEvent(new Event('change',{bubbles:true}))");
    check("correction request closed","has('Approved') && has('Late')");
   }
   return;
  }

  if(mode.equals("fixtureFinish")){
   if(role.equals("security")){
    records("entry");check("decision visible","has('Approved')");submit("Record entry","{id:ref()}");records("entry");check("entry persisted","has('Inside')");submit("Record exit","{id:ref()}");records("entry");check("exit persisted","has('Exited')");
   }
   if(role.equals("student")){
    records("notifications");check("complaint notice","has('Resolved')");
    js("Array.from(document.querySelectorAll('.campus-rows li')).find(n=>n.innerText.includes('Resolved')).querySelector('a[href*=message]').click()");
    check("message detail","has('Open related record')");js("press('Open related record')");check("related record","has('Lab review')");
    records("notifications");js("press('Use reference')");Thread.sleep(450);submit("Mark as read","{}");records("notifications");check("stored receipt","has('Status · Read')");
   }
   return;
  }
  if(role.equals("student")){
   records("complaints");submit("student file","{category:'Academic',subject:'Lab review',details:'Local isolated test'}");records("complaints");check("complaint readback","has('Lab review')");
   records("leave");submit("student leave","{kind:'Personal',start:'2031-01-20',end:'2031-01-21',reason:'Lab leave'}");records("leave");check("leave readback","has('Pending')");
  }
  if(role.equals("teacher")){
   records("leave");submit("teacher leave","{kind:'Annual',start:'2031-01-22',end:'2031-01-23',reason:'Lab leave'}");records("leave");check("leave readback","has('Pending')");
   records("attendance");submit("Request correction","{id:ref(),status:'Late',reason:'Teacher review'}");
  }
  if(role.equals("security")){records("registration");submit("visitor","{visitor:'Test visitor',host:'Library',purpose:'Research',until:'2031-01-01T12:00'}");records("visitors");check("visitor readback","has('Test visitor')");}
  if(role.equals("librarian")){records("books");submit("catalogue","{title:'Lab book',author:'Local author'}");records("books");check("book readback","has('Lab book')");
   String book=js("return el('.campus-rows li strong small').innerText.split('·').pop().trim()");
   records("inventory");submit("Add copy","{bookId:"+book+",barcode:'DEMO-LAB-1'}");
   records("borrowing");submit("Issue loan","{barcode:'DEMO-LAB-1',institutionalId:'DEMO-S01',due:'2031-01-01T09:00'}");
   records("returns");check("loan persisted","has('On loan')");records("books");check("copy unavailable while lent","has('Unavailable')");records("returns");submit("Return copy","{id:ref()}");
   records("returns");check("return persisted","has('Returned')");records("books");check("available again","has('Available')");
  }
  if(role.equals("admin")){
   records("complaints");check("student complaint","has('Lab review')");
   js("press('Use reference')");Thread.sleep(550);
   submit("administrator reply","{message:'Checked in lab',resolve:'Resolved'}");records("complaints");check("resolution readback","has('Resolved')");
   records("visitors");submit("Review visit","{id:ref(),status:'Approved',decision:'Test reviewed'}");records("visitors");check("visit decision","has('Approved')");
   records("leave");submit("Review leave","{id:ref(),status:'Approved',decision:'Test reviewed'}");records("leave");check("leave decision","has('Approved')");
   records("attendance");submit("Review correction","{id:ref(),status:'Approved',decision:'Test reviewed'}");records("attendance");check("correction decision","has('Approved')");
   records("reports");
  }
 }
 @Override public void onStart(){
  try{if(!role.matches("student|teacher|librarian|admin|security"))throw new IllegalArgumentException();execute();note("COMPLETE");finish(Activity.RESULT_OK,new Bundle());}
  catch(Throwable e){
   note("FAIL "+step);
   try{for(String x:new String[]{"Sign-in failed","Unable to connect","Sign in to continue","Check your entries","Access denied","Too many requests","Something went wrong","Try again","Retry","Sign in","Sign out","Dashboard","Saved","Apply filters","No matching","session expired"}){
    if("true".equals(js("return has('"+x+"')")))note("visible "+x);
   }}catch(Throwable ignored){}
   try{if("true".equals(js("return !!el('.avatar-btn')")))signout();}catch(Throwable ignored){}
   finish(Activity.RESULT_CANCELED,new Bundle());
  }
 }
}
