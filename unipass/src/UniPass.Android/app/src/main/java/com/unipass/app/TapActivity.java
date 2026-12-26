package com.unipass.app;

import android.Manifest;
import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.nfc.*;
import android.nfc.cardemulation.CardEmulation;
import android.nfc.tech.IsoDep;
import android.os.*;
import android.view.*;
import android.widget.*;
import java.io.IOException;
import java.util.Arrays;
import java.util.concurrent.*;
import java.util.concurrent.atomic.AtomicBoolean;

/** Local rehearsal only. No database credential or network client is available to this flow. */
public final class TapActivity extends Activity {
    private final Handler main=new Handler(Looper.getMainLooper());
    private final ExecutorService analysis=Executors.newSingleThreadExecutor();
    private final LocalFace face=new LocalFace();
    private final AtomicBoolean polling=new AtomicBoolean();
    private final TapProtocol.Session session=new TapProtocol.Session();
    private static final int LILAC=0xffcabaff, MINT=0xff75ead0, SOFT=0xffd3d0e6, WHITE=0xfff7f6ff;
    private LinearLayout page;
    private ScrollView scroll;
    private TextView notice;
    private NfcAdapter nfc;
    private CardEmulation service;
    private boolean active, listening, pendingPermission, away, home;
    private int version;
    private Preview camera;
    private float[] reference;
    private String via;
    private enum Lens { ENROLL, MATCH, QR }
    private Lens requested;
    private int dp(int n){return Math.round(getResources().getDisplayMetrics().density*n);}
    @Override protected void onCreate(Bundle state){
        super.onCreate(state);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE|WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        scroll=new ScrollView(this);
        scroll.setFillViewport(true);scroll.setBackgroundResource(R.drawable.surface);
        if(Build.VERSION.SDK_INT>=30)scroll.setOnApplyWindowInsetsListener((v,w)->{
            android.graphics.Insets i=w.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());
            v.setPadding(i.left,i.top,i.right,i.bottom);return WindowInsets.CONSUMED;
        });
        page=new LinearLayout(this);page.setOrientation(LinearLayout.VERTICAL);
        page.setPadding(dp(22),dp(18),dp(22),dp(24));scroll.addView(page);setContentView(scroll);
        nfc=NfcAdapter.getDefaultAdapter(this);
    }
    private TextView text(String s,int size,int color,boolean strong){
        TextView v=new TextView(this);v.setText(s);v.setTextSize(size);v.setTextColor(color);
        v.setTypeface(Typeface.create(strong?"sans-serif-medium":"sans-serif",Typeface.NORMAL));
        v.setPadding(0,dp(6),0,dp(6));v.setLineSpacing(dp(2),1f);page.addView(v);return v;
    }
    private void note(String message){
        notice=text(message,16,MINT,false);
        notice.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
    }
    private Button button(String title,boolean primary,Runnable action){
        Button b=new Button(this);
        b.setText(title);b.setAllCaps(false);b.setTextSize(16);b.setMinHeight(dp(52));
        b.setBackgroundTintList(null);b.setBackgroundResource(primary?R.drawable.connect_button:R.drawable.connection);
        b.setTextColor(primary?0xff151425:WHITE);b.setPadding(dp(10),dp(9),dp(10),dp(9));
        b.setOnClickListener(v->action.run());
        LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,-2);lp.topMargin=dp(10);page.addView(b,lp);return b;
    }
    private void stopDevices(){
        version++;
        main.removeCallbacksAndMessages(null);
        PassService.show(false);
        if(camera!=null){camera.stop();camera=null;}
        if(service!=null){
            try{service.unsetPreferredService(this);}catch(RuntimeException ignored){}
            service=null;
        }
        if(listening){
            try{nfc.disableReaderMode(this);}catch(RuntimeException ignored){}
            listening=false;
        }
    }
    private void start(String group,String title){
        stopDevices();home=false;page.removeAllViews();
        TextView heading=text("UNIPASS    /    "+group,12,LILAC,true);heading.setLetterSpacing(0.12f);
        text(title,28,WHITE,true);
        scroll.scrollTo(0,0);
    }
    private boolean enabled(){return nfc!=null && nfc.isEnabled();}
    private boolean hce(){return getPackageManager().hasSystemFeature(PackageManager.FEATURE_NFC_HOST_CARD_EMULATION);}
    private void clear(){
        LocalFace.wipe(reference);reference=null;session.cancel();
    }
    private void menu(){
        clear();
        start("OFFLINE LAB","Phone-to-phone demo");home=true;
        text("Choose the student card on one phone and the reader on the other. Keep both screens open and unlocked.",16,SOFT,false);
        note("NFC   ·   "+(nfc==null?"Unavailable":enabled()?"Enabled":"Off")+"\nCard emulation (HCE)   ·   "+(hce()?"Supported":"Unavailable"));
        if(!enabled()&&nfc!=null)button("Open NFC settings",false,()->{
            try{startActivity(new Intent(android.provider.Settings.ACTION_NFC_SETTINGS));}
            catch(ActivityNotFoundException e){notice.setText("Search Settings for NFC.");}
        });
        if(!hce())text("Use this phone as the reader or show its QR code.",15,SOFT,false);
        button("Student card",true,this::card);
        button("Reader station",false,this::station);
        text("One fictional pass · CS-204\nNo real campus access or attendance changes.",14,SOFT,false);
        button("Back to UniPass",false,this::finish);
    }
    private void card(){
        start("STUDENT","My sample pass");
        TextView pass=text("UET LAHORE    /    CS-204\n\nAreeba Khan\nDEMO-CS-001    •    DEMO-0001",19,0xff19162f,true);
        GradientDrawable grad=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{0xffbce9ff,0xffcec1ff,0xffefdaff});
        grad.setCornerRadius(dp(22));pass.setBackground(grad);pass.setPadding(dp(20),dp(22),dp(20),dp(22));
        note("Show the QR code to the reader.");
        pass.setGravity(Gravity.CENTER_VERTICAL);
        if(enabled()&&hce()&&active){
            PassService.show(true);
            long before=PassService.count();
            try{
                service=CardEmulation.getInstance(nfc);
                service.setPreferredService(this,new ComponentName(this,PassService.class));
            }catch(RuntimeException ignored){service=null;}
            notice.setText("Ready to tap. Hold the backs of the phones together for a moment.");
            int ticket=version;
            main.postDelayed(new Runnable(){
                public void run(){
                    if(version!=ticket)return;
                    if(PassService.count()>before)notice.setText("Pass sent. Check the reader for the result.");
                    else main.postDelayed(this,300);
                }
            },300);
        }
        try{
            int edge=512;
            ImageView qr=new ImageView(this);
            qr.setImageBitmap(Bitmap.createBitmap(DemoQr.pixels(edge),edge,edge,Bitmap.Config.ARGB_8888));
            qr.setContentDescription("Backup QR for the fictional student");
            LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(dp(195),dp(195));lp.gravity=Gravity.CENTER_HORIZONTAL;
            page.addView(qr,lp);
        }catch(Exception e){notice.setText("QR could not be drawn. Try an NFC tap.");}
        text("Sample card only. Leaving this screen stops emulation.",14,SOFT,false);
        button("Close card",false,this::menu);
    }
    private void station(){
        start("READER  /  CS-204","Reader station");
        text("For a quick connection check, read the sample pass. For attendance, first enroll a volunteer on this phone.",16,SOFT,false);
        note("Tap tests never mark attendance.");
        button("Test a tap or QR",true,()->listen("Connection test only"));
        button("Set up face check",false,()->{
            new AlertDialog.Builder(this).setTitle("Volunteer permission")
                .setMessage("Only continue with a willing adult. This rehearsal compares two front-camera frames on this phone. The face reference stays in memory until you finish, leave or switch apps. No liveness check. No photos are saved or sent.")
                .setNegativeButton("Cancel",null).setPositiveButton("I agree",(d,id)->requestLens(Lens.ENROLL)).show();
        });
        button("Back",false,this::menu);
    }
    private void listen(String info){
        session.cancel();
        if(session.failures()>=5){clear();start("REVIEW","No mark added");
            text("Five failed comparisons. End this rehearsal and review with the teacher.",17,SOFT,false);
            button("End demo",true,this::finish);return;}
        start("READER  /  CS-204",reference==null?"Test the connection":"Read student pass");
        text(info,16,SOFT,false);
        note("Use the QR option below.");
        final int ticket=version;
        if(enabled() && active){
            try{
                nfc.enableReaderMode(this,tag->read(tag,ticket),NfcAdapter.FLAG_READER_NFC_A|NfcAdapter.FLAG_READER_SKIP_NDEF_CHECK,null);
                listening=true;
                notice.setText("Waiting for NFC…\nTouch the backs together. Move slowly near the cameras if needed.");
            }catch(RuntimeException e){notice.setText("Reader unavailable. Use the backup QR.");}
        }
        button("Scan QR instead",false,()->requestLens(Lens.QR));
        button("End session",false,this::menu);
    }
    private void read(Tag tag,int ticket){
        if(!polling.compareAndSet(false,true))return;
        boolean ok=false;
        try(IsoDep link=IsoDep.get(tag)){
            if(link!=null){
                link.connect();link.setTimeout(2200);
                if(Arrays.equals(link.transceive(TapProtocol.SELECT),TapProtocol.success())){
                    byte[] ask=TapProtocol.request();
                    ok=TapProtocol.accepts(ask,link.transceive(ask));
                }
            }
        }catch(IOException|RuntimeException ignored){}
        finally{polling.set(false);}
        final boolean accepted=ok;
        main.post(()->{
            if(ticket!=version||!active||!listening)return;
            if(accepted)received("NFC");
            else notice.setText("No valid UniPass response. Separate the phones and tap again, or scan the QR.");
        });
    }
    private long now(){return SystemClock.elapsedRealtime();}
    private void received(String method){
        via=method;
        if(reference==null){
            start("CONNECTION TEST",method+" read successful");
            note("DEMO-0001   ·   Areeba Khan");
            text("The reader received the sample pass. No attendance was recorded.",17,SOFT,false);
            button("Read again",true,()->listen("Connection test only"));
            button("Reader options",false,this::station);return;
        }
        if(session.begin(method,now()))requestLens(Lens.MATCH);
    }
    private void requestLens(Lens mode){
        if(checkSelfPermission(Manifest.permission.CAMERA)!=PackageManager.PERMISSION_GRANTED){
            requested=mode;pendingPermission=true;
            requestPermissions(new String[]{Manifest.permission.CAMERA},3);
        }else capture(mode);
    }
    @Override public void onRequestPermissionsResult(int code,String[] permissions,int[] results){
        super.onRequestPermissionsResult(code,permissions,results);
        if(code!=3)return;
        pendingPermission=false;
        if(results.length==0||results[0]!=PackageManager.PERMISSION_GRANTED){
            requested=null;clear();menu();notice.setText("Camera permission denied. NFC tap tests still work.");
        }else if(active && requested!=null){Lens m=requested;requested=null;capture(m);}
    }
    private void capture(Lens mode){
        boolean qr=mode==Lens.QR;
        start(qr?"QR BACKUP":"LOCAL FACE CHECK",qr?"Scan sample pass":mode==Lens.ENROLL?"Enroll volunteer":"Compare face");
        text(qr?"Center the full QR code in the frame.":mode==Lens.ENROLL?"One face, straight ahead in even light.":via+" received  ·  DEMO-0001",15,SOFT,false);
        int width=Math.min(dp(232),getResources().getDisplayMetrics().widthPixels-dp(48));
        LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(width,width*4/3);lp.gravity=Gravity.CENTER_HORIZONTAL;
        note("Opening camera…");
        Button snap=button(qr?"Read QR":mode==Lens.ENROLL?"Use this face":"Check match",true,()->{});
        snap.setEnabled(false);
        camera=new Preview(this,!qr,()->{
            notice.setText("Camera unavailable. Check camera access, close other camera apps and retry.");snap.setEnabled(false);
        },()->{snap.setEnabled(true);notice.setText("Ready to capture");});
        page.addView(camera,page.indexOfChild(notice),lp);
        final int ticket=version;
        snap.setOnClickListener(v->{
            if(camera==null||!camera.isAvailable()||ticket!=version)return;
            Bitmap frame=null;
            try{frame=camera.getBitmap(480,640);}catch(RuntimeException ignored){}
            if(frame==null){notice.setText("No frame yet. Try again.");return;}
            camera.stop();camera=null;
            snap.setEnabled(false);notice.setText("Checking on this phone…");
            final Bitmap sample=frame;
            analysis.execute(()->process(mode,sample,ticket));
        });
        if(mode==Lens.MATCH){
            TextView timer=text("",15,LILAC,true);
            main.post(new Runnable(){
                public void run(){
                    if(version!=ticket)return;
                    int left=session.left(now());
                    if(left==0){listen("The 90 seconds expired. Read the pass again.");return;}
                    timer.setText(left+" seconds left");main.postDelayed(this,500);
                }
            });
        }
        button("Cancel",false,()->{if(mode==Lens.ENROLL)menu();else listen("Read the card to continue.");});
    }
    private void process(Lens mode,Bitmap frame,int ticket){
        float[] embedding=null; boolean validQr=false; boolean failed=false;
        try{
            if(mode==Lens.QR){
                int[] data=new int[480*640];frame.getPixels(data,0,480,0,0,480,640);
                validQr=DemoQr.scan(data,480,640);
            }else embedding=face.extract(getApplicationContext(),frame);
        }catch(Exception|LinkageError e){failed=true;}
        finally{frame.recycle();}
        final float[] vector=embedding;final boolean valid=validQr,problem=failed;
        runOnUiThread(()->{
            if(ticket!=version||!active){LocalFace.wipe(vector);return;}
            if(problem){clear();menu();notice.setText("Image processing unavailable. Use the NFC connection test.");return;}
            if(mode==Lens.QR && valid){received("QR");return;}
            if(mode==Lens.QR || vector==null){
                capture(mode);
                text(mode==Lens.QR?"Show only the sample QR and try again.":"Move closer. Keep only one face in view and try again.",15,LILAC,true);
                return;
            }
            if(mode==Lens.ENROLL){reference=vector;listen("Face reference ready. Present the sample pass now.");return;}
            double score=LocalFace.similarity(reference,vector);LocalFace.wipe(vector);
            if(!session.waiting(now())){listen("Time expired. Read again.");return;}
            if(!session.compare(score,now())){listen("No match. No mark added. Read the pass again.");return;}
            clear();start("SAMPLE ATTENDANCE","Face matched");
            note("Areeba Khan   ·   CS-204\n"+via+" + face check   ·   Present");
            text("Open the offline portal on this reader to see the mark in Student → Notifications. It resets when you leave the portal.",16,SOFT,false);
            button("View in offline portal",true,()->{
                setResult(RESULT_OK,new Intent().putExtra("mode",session.recorded()));finish();
            });
            button("Discard and exit",false,this::finish);
        });
    }
    @Override protected void onResume(){
        super.onResume();active=true;
        if(pendingPermission)return;
        if(requested!=null){Lens m=requested;requested=null;capture(m);return;}
        if(session.recorded()!=null){finish();return;}
        menu();
        if(away){notice.append("\nPrevious session cleared for privacy.");away=false;}
    }
    @Override protected void onPause(){
        active=false;stopDevices();
        if(!pendingPermission){clear();away=true;}
        super.onPause();
    }
    @Override public void onBackPressed(){if(home||session.recorded()!=null)finish();else menu();}
    @Override protected void onDestroy(){stopDevices();clear();analysis.shutdown();super.onDestroy();}
}
