package com.unipass.app;

import android.app.*;
import android.content.*;
import android.graphics.Color;
import android.net.Uri;
import android.os.Bundle;
import android.text.InputType;
import android.view.*;
import android.webkit.*;
import android.widget.*;
import java.io.*;
import java.util.*;
import java.util.concurrent.atomic.AtomicBoolean;

public final class MainActivity extends Activity {
    private static final int SAVE=73;
    private FrameLayout root;
    private WebView browser;
    private String origin;
    private byte[] pending;
    private boolean hidden, demo;
    private static final String SAMPLE_ORIGIN="https://demo.unipass.invalid";
    private final AtomicBoolean exporting=new AtomicBoolean();

    @Override protected void onCreate(Bundle b){
        super.onCreate(b);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
        if(android.os.Build.VERSION.SDK_INT>=30)getWindow().setDecorFitsSystemWindows(false);
        root=new FrameLayout(this);
        root.setBackgroundColor(Color.BLACK);
        if(android.os.Build.VERSION.SDK_INT>=30)root.setOnApplyWindowInsetsListener((v,w)->{
            android.graphics.Insets s=w.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout()|WindowInsets.Type.ime());
            v.setPadding(s.left,s.top,s.right,s.bottom);
            return WindowInsets.CONSUMED;
        });
        setContentView(root);
        String previous=getPreferences(0).getString("server",null);
        if(previous==null)setup();
        else try {open(previous);} catch(IllegalArgumentException badHost){setup();}
    }
    private int dp(int v){return (int)(v*getResources().getDisplayMetrics().density);}
    private TextView label(String text,int size){
        TextView t=new TextView(this);
        t.setText(text);t.setTextColor(Color.WHITE);t.setTextSize(size);
        t.setPadding(0,dp(8),0,dp(8));
        return t;
    }
    private Button action(String caption,boolean primary) {
        Button b=new Button(this);
        b.setText(caption);b.setAllCaps(false);
        b.setBackgroundTintList(null);
        b.setBackgroundResource(primary?R.drawable.connect_button:R.drawable.connection);
        b.setTextColor(primary?Color.rgb(15,15,24):Color.WHITE);
        b.setMinHeight(dp(50));b.setPadding(dp(12),dp(8),dp(12),dp(8));
        return b;
    }
    private void setup(){
        demo=false;hidden=false;
        root.removeAllViews();
        LinearLayout box=new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        box.setPadding(dp(24),dp(24),dp(24),dp(24));
        ScrollView scroll=new ScrollView(this);scroll.setBackgroundResource(R.drawable.surface);scroll.addView(box);root.addView(scroll);
        ImageView icon=new ImageView(this);icon.setImageResource(R.drawable.crest);icon.setScaleType(ImageView.ScaleType.FIT_CENTER);
        box.addView(icon,new LinearLayout.LayoutParams(dp(86),dp(86)));
        box.addView(label("UniPass",34));
        TextView subtitle=label("UET Lahore   /   Campus portal",16);
        subtitle.setTextColor(Color.rgb(204,199,255));box.addView(subtitle);
        Button tap=action("Phone-to-phone demo",true);
        tap.setOnClickListener(v->launchTap());
        box.addView(tap,new LinearLayout.LayoutParams(-1,-2));
        box.addView(label("NFC card, reader and QR backup. Works offline.",15));
        Button sample=action("Explore offline demo",false);
        sample.setOnClickListener(v->open(null));
        LinearLayout.LayoutParams sampleSize=new LinearLayout.LayoutParams(-1,-2);
        sampleSize.setMargins(0,dp(20),0,dp(4));box.addView(sample,sampleSize);
        box.addView(label("Try five roles with sample records. No server, account or Wi-Fi needed.",15));
        View line=new View(this);line.setBackgroundColor(0x44ffffff);
        LinearLayout.LayoutParams sep=new LinearLayout.LayoutParams(-1,dp(1));
        sep.setMargins(0,dp(16),0,dp(14));box.addView(line,sep);
        box.addView(label("Connect to your campus",22));
        box.addView(label("Enter the private IPv4 address shown by the UniPass mobile launcher. Use a trusted Wi-Fi network.",16));
        EditText address=new EditText(this);
        address.setSingleLine(true);
        address.setHint("Laptop IPv4 address");
        address.setContentDescription("Laptop IPv4 address");
        address.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_VARIATION_URI);
        address.setText(getPreferences(0).getString("server",""));
        box.addView(address);
        Button next=action("Connect securely",false);
        next.setOnClickListener(v->{
            String host=address.getText().toString().trim();
            try {Endpoint.origin(host);}catch(IllegalArgumentException ex){address.setError("Enter a private IPv4 address without a port.");return;}
            if(!host.equals(getPreferences(0).getString("server",null))){
                next.setEnabled(false);
                CookieManager.getInstance().removeAllCookies(ok->{
                    WebStorage.getInstance().deleteAllData();
                    getPreferences(0).edit().putString("server",host).apply();
                    open(host);
                });
            }else open(host);
        });
        LinearLayout.LayoutParams connectSize=new LinearLayout.LayoutParams(-1,-2);
        connectSize.setMargins(0,dp(14),0,dp(20));
        box.addView(next,connectSize);
        box.addView(label("Version 1.4   ·   Test build   ·   HTTPS 5443",14));
        box.addView(label("Live access requires the server paired with this build. To use a different development issuer, rebuild with its public certificate.",15));
    }
    private String receipt;
    private void launchTap(){
        startActivityForResult(new Intent(this,TapActivity.class),74);
    }
    public static final class DemoReceipt {
        private String value;
        DemoReceipt(String mode){value=mode;}
        @JavascriptInterface public synchronized String take(){
            String result=value; value=null; return result;
        }
    }
    private void open(String host){
        demo=host==null;
        final boolean offline=demo;
        origin=offline?SAMPLE_ORIGIN:Endpoint.origin(host);
        final String allowedOrigin=origin;
        hidden=false;
        root.removeAllViews();
        browser=new WebView(this);
        browser.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO_EXCLUDE_DESCENDANTS);
        WebView.setWebContentsDebuggingEnabled(false);
        WebSettings options=browser.getSettings();
        options.setJavaScriptEnabled(true);
        options.setAllowFileAccess(false);options.setAllowContentAccess(false);
        options.setDomStorageEnabled(!offline);
        options.setBlockNetworkLoads(offline);
        options.setGeolocationEnabled(false);
        options.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        options.setCacheMode(WebSettings.LOAD_NO_CACHE);
        options.setSupportMultipleWindows(false);
        options.setJavaScriptCanOpenWindowsAutomatically(false);
        CookieManager.getInstance().setAcceptThirdPartyCookies(browser,false);
        browser.setWebViewClient(new WebViewClient(){
            @Override public boolean onRenderProcessGone(WebView view,RenderProcessGoneDetail detail){
                // The failed view cannot be reused, including to flush its history.
                if(view!=browser)return true;
                browser=null;
                if(view.getParent() instanceof ViewGroup)((ViewGroup)view.getParent()).removeView(view);
                view.destroy();
                if(!isFinishing()&&!isDestroyed()){
                    setup();
                    Toast.makeText(MainActivity.this,"The page closed unexpectedly. Reopen it and check recent changes.",Toast.LENGTH_LONG).show();
                }
                return true;
            }
            @Override public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest r){
                return !same(r.getUrl(),allowedOrigin) || r.getUrl().getPath().startsWith("/api/");
            }
            @Override public WebResourceResponse shouldInterceptRequest(WebView v,WebResourceRequest request){
                Uri u=request.getUrl();
                if(!same(u,allowedOrigin))return denied();
                String name=u.getEncodedPath();
                if(name.startsWith("/api/"))return offline||request.isForMainFrame()?denied():null;
                if(!request.getMethod().equals("GET"))return denied();
                String asset="index.html";
                if(!request.isForMainFrame()){
                    if(!name.matches("/assets/[A-Za-z0-9_.-]+[.](js|css|woff2|svg|png|webp)"))return denied();
                    asset=name.substring(1);
                }
                String type=asset.endsWith(".js")?"application/javascript":asset.endsWith(".css")?"text/css":
                    asset.endsWith(".woff2")?"font/woff2":asset.endsWith(".svg")?"image/svg+xml":
                    asset.endsWith(".png")?"image/png":asset.endsWith(".webp")?"image/webp":"text/html";
                try{
                    Map<String,String> headers=new HashMap<>();
                    headers.put("Content-Security-Policy","default-src 'none'; connect-src "+(offline?"'none'":"'self'")+"; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'");
                    headers.put("X-Content-Type-Options","nosniff");
                    headers.put("Cache-Control","no-store");
                    return new WebResourceResponse(type,type.startsWith("font/")?null:"UTF-8",200,"OK",headers,getAssets().open("public/"+asset));
                }catch(IOException e){return denied();}
            }
        });
        if(offline && receipt!=null)browser.addJavascriptInterface(new DemoReceipt(receipt),"UniPassTap");
        receipt=null;
        browser.addJavascriptInterface(new Reports(),"UniPassFiles");
        browser.setWebChromeClient(new WebChromeClient(){
            @Override public boolean onConsoleMessage(ConsoleMessage m){return true;}
            @Override public void onPermissionRequest(PermissionRequest r){r.deny();}
        });
        LinearLayout wrap=new LinearLayout(this);
        wrap.setOrientation(LinearLayout.VERTICAL);
        if(offline){
            LinearLayout bar=new LinearLayout(this);
            bar.setGravity(Gravity.CENTER_VERTICAL);
            bar.setBackgroundColor(Color.rgb(20,19,33));bar.setPadding(dp(10),dp(3),dp(8),dp(3));
            TextView chip=label("DEMO",13);chip.setTextColor(Color.rgb(191,195,255));
            bar.addView(chip,new LinearLayout.LayoutParams(0,-2,1));
            Button roles=action("Switch role",false), exit=action("Exit demo",false);
            roles.setOnClickListener(v->{
                if(browser!=null&&demo)browser.evaluateJavascript("window.dispatchEvent(new Event('unipass-demo-switch'))",null);
            });
            exit.setOnClickListener(v->leaveDemo());
            bar.addView(roles);bar.addView(exit);wrap.addView(bar);
        }else{
        TextView connection=label("  UniPass    ·    "+host+"    ·    Change server  ",14);
        connection.setBackgroundResource(R.drawable.connection);
        connection.setGravity(Gravity.CENTER);connection.setMinHeight(dp(48));
        connection.setFocusable(true);connection.setClickable(true);
        connection.setOnClickListener(v->new AlertDialog.Builder(this).setTitle("Change server?")
            .setMessage("Sign out first if connected. Changing servers removes the local session and unsaved entries.")
            .setNegativeButton("Cancel",null).setPositiveButton("Continue",(d,i)->{
                closeWeb();getPreferences(0).edit().remove("server").apply();
                CookieManager.getInstance().removeAllCookies(ok->{WebStorage.getInstance().deleteAllData();setup();});
            }).show());
        connection.setOnLongClickListener(v->{launchTap();return true;});
        connection.setText("  "+host+"   ·   Change server   ·   Hold for demo  ");
        wrap.addView(connection);
        }
        wrap.addView(browser,new LinearLayout.LayoutParams(-1,0,1));
        root.addView(wrap);
        browser.loadUrl(origin+"/login");
    }
    private void leaveDemo(){
        closeWeb();
        setup();
    }
    private boolean same(Uri uri,String origin){return ("https".equals(uri.getScheme())&&origin.equals("https://"+uri.getEncodedAuthority()));}
    private WebResourceResponse denied(){return new WebResourceResponse("text/plain","utf-8",403,"Forbidden",Collections.emptyMap(),new ByteArrayInputStream(new byte[0]));}
    private void closeWeb(){
        if(browser!=null){
            WebView v=browser;browser=null;
            ((ViewGroup)v.getParent()).removeView(v);
            v.removeJavascriptInterface("UniPassFiles");
            v.stopLoading();v.clearHistory();v.destroy();
        }
    }
    @Override public void onBackPressed(){
        WebView v=browser;
        if(v==null){super.onBackPressed();return;}
        v.evaluateJavascript("(()=>{if(document.querySelector('[role=dialog],[role=menu]'))return 'dismiss'; if(/\\/(dashboard|login|session-expired)$/.test(location.pathname))return 'exit';return 'back'})()",s->{
            if(v!=browser)return;
            if(s==null)return;
            if(s.contains("dismiss")){v.dispatchKeyEvent(new KeyEvent(0,KeyEvent.KEYCODE_ESCAPE));v.dispatchKeyEvent(new KeyEvent(1,KeyEvent.KEYCODE_ESCAPE));}
            else if(s.contains("back") && v.canGoBack())v.goBack();
            else if(demo){
                if(v.getUrl()!=null&&v.getUrl().endsWith("/login"))leaveDemo();
                else v.evaluateJavascript("window.dispatchEvent(new Event('unipass-demo-switch'))",null);
            }else moveTaskToBack(true);
        });
    }
    @Override protected void onPause(){
        super.onPause();
        if(browser!=null){browser.setVisibility(View.INVISIBLE);browser.onPause();hidden=true;CookieManager.getInstance().flush();}
    }
    @Override protected void onResume(){
        super.onResume();
        if(browser!=null && hidden){
            hidden=false;
            if(demo){browser.onResume();browser.setVisibility(View.VISIBLE);return;}
            // Destroy any private pixels before a new session check. A visual-state
            // callback on the previous WebView can fire before navigation commits.
            String host=Uri.parse(origin).getHost();
            closeWeb();
            open(host);
        }
    }
    @Override protected void onDestroy(){closeWeb();clearPending();super.onDestroy();}
    private void feedback(String message){Toast.makeText(this,message,Toast.LENGTH_LONG).show();}
    private void clearPending(){if(pending!=null)Arrays.fill(pending,(byte)0);pending=null;exporting.set(false);}
    private final class Reports{
        @JavascriptInterface public boolean save(String name,String payload){
            if(name==null || payload==null || payload.length()>11184812 ||
                !name.matches("UniPass-[a-z]+-[0-9]{4}-[0-9]{2}-[0-9]{2}[.](pdf|csv|xlsx)")||
                !exporting.compareAndSet(false,true))return false;
            try{
                byte[] data=android.util.Base64.decode(payload,android.util.Base64.NO_WRAP);
                if(data.length==0 || data.length>8388608)throw new IllegalArgumentException();
                runOnUiThread(()->{
                    if(browser==null || hidden){Arrays.fill(data,(byte)0);exporting.set(false);return;}
                    pending=data;
                    Intent save=new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE)
                        .setType(name.endsWith(".csv")?"text/csv":name.endsWith(".pdf")?"application/pdf":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
                        .putExtra(Intent.EXTRA_TITLE,name);
                    try{startActivityForResult(save,SAVE);}catch(ActivityNotFoundException e){clearPending();feedback("A document picker is required.");}
                });
                return true;
            }catch(IllegalArgumentException e){exporting.set(false);return false;}
        }
    }
    @Override protected void onActivityResult(int code,int result,Intent data){
        super.onActivityResult(code,result,data);
        if(code==74){
            if(result==RESULT_OK && data!=null){
                String source=data.getStringExtra("mode");
                if("NFC".equals(source)||"QR".equals(source)){
                    closeWeb();
                    receipt=source;
                    open(null);
                }
            }
            return;
        }
        if(code!=SAVE)return;
        if(result!=RESULT_OK||pending==null||data==null||data.getData()==null){
            clearPending(); feedback("No report saved.");return;
        }
        try(OutputStream out=getContentResolver().openOutputStream(data.getData(),"wt")){
            if(out==null)throw new IOException();
            out.write(pending);out.flush();feedback("Report saved.");
        }catch(IOException|SecurityException e){feedback("Save failed. Check the destination.");}
        finally{clearPending();}
    }
}
