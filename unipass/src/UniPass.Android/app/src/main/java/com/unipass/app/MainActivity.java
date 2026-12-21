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
    private boolean hidden;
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
        if(previous==null)setup();else open(previous);
    }
    private int dp(int v){return (int)(v*getResources().getDisplayMetrics().density);}
    private TextView label(String text,int size){
        TextView t=new TextView(this);
        t.setText(text);t.setTextColor(Color.WHITE);t.setTextSize(size);
        t.setPadding(0,dp(8),0,dp(8));
        return t;
    }
    private void setup(){
        root.removeAllViews();
        LinearLayout box=new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        box.setPadding(dp(24),dp(42),dp(24),dp(20));
        ScrollView scroll=new ScrollView(this);scroll.setBackgroundResource(R.drawable.surface);scroll.addView(box);root.addView(scroll);
        ImageView icon=new ImageView(this);icon.setImageResource(R.drawable.badge);
        box.addView(icon,new LinearLayout.LayoutParams(dp(86),dp(86)));
        box.addView(label("UET Lahore",34));
        box.addView(label("Connect to your campus",22));
        box.addView(label("Enter the private IPv4 address shown by the UniPass mobile launcher. Use a trusted Wi-Fi network.",16));
        EditText address=new EditText(this);
        address.setSingleLine(true);
        address.setHint("Laptop IPv4 address");
        address.setContentDescription("Laptop IPv4 address");
        address.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_VARIATION_URI);
        address.setText(getPreferences(0).getString("server",""));
        box.addView(address);
        Button next=new Button(this);next.setText("Connect securely");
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
        next.setBackgroundTintList(null);
        next.setBackgroundResource(R.drawable.connect_button);
        next.setTextColor(Color.rgb(15,15,24));
        next.setAllCaps(false);
        LinearLayout.LayoutParams connectSize=new LinearLayout.LayoutParams(-1,dp(54));
        connectSize.setMargins(0,dp(14),0,dp(20));
        box.addView(next,connectSize);
        box.addView(label("Development build   ·   HTTPS 5443",14));
        box.addView(label("This build trusts only the certificate issued by your development computer. In the Android emulator use 10.0.2.2.",15));
    }
    private void open(String host){
        origin=Endpoint.origin(host);
        root.removeAllViews();
        browser=new WebView(this);
        browser.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO_EXCLUDE_DESCENDANTS);
        WebView.setWebContentsDebuggingEnabled(false);
        WebSettings options=browser.getSettings();
        options.setJavaScriptEnabled(true);
        options.setAllowFileAccess(false);options.setAllowContentAccess(false);
        options.setDomStorageEnabled(true);
        options.setGeolocationEnabled(false);
        options.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        options.setCacheMode(WebSettings.LOAD_NO_CACHE);
        options.setSupportMultipleWindows(false);
        options.setJavaScriptCanOpenWindowsAutomatically(false);
        CookieManager.getInstance().setAcceptThirdPartyCookies(browser,false);
        browser.setWebViewClient(new WebViewClient(){
            @Override public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest r){
                return !same(r.getUrl()) || r.getUrl().getPath().startsWith("/api/");
            }
            @Override public WebResourceResponse shouldInterceptRequest(WebView v,WebResourceRequest request){
                Uri u=request.getUrl();
                if(!same(u))return denied();
                String name=u.getEncodedPath();
                if(name.startsWith("/api/")&&!request.isForMainFrame())return null;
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
                    headers.put("Content-Security-Policy","default-src 'none'; connect-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'");
                    headers.put("X-Content-Type-Options","nosniff");
                    headers.put("Cache-Control","no-store");
                    return new WebResourceResponse(type,type.startsWith("font/")?null:"UTF-8",200,"OK",headers,getAssets().open("public/"+asset));
                }catch(IOException e){return denied();}
            }
        });
        browser.addJavascriptInterface(new Reports(),"UniPassFiles");
        browser.setWebChromeClient(new WebChromeClient(){
            @Override public boolean onConsoleMessage(ConsoleMessage m){return true;}
            @Override public void onPermissionRequest(PermissionRequest r){r.deny();}
        });
        LinearLayout wrap=new LinearLayout(this);
        wrap.setOrientation(LinearLayout.VERTICAL);
        TextView connection=label("  UniPass    ·    "+host+"    ·    Change server  ",14);
        connection.setBackgroundResource(R.drawable.connection);
        connection.setGravity(Gravity.CENTER);connection.setMinHeight(dp(48));
        connection.setFocusable(true);connection.setClickable(true);
        connection.setOnClickListener(v->new AlertDialog.Builder(this).setTitle("Change server?")
            .setMessage("Sign out first if connected. Changing servers removes the local session and unsaved entries.")
            .setNegativeButton("Cancel",null).setPositiveButton("Continue",(d,i)->{
                closeWeb();CookieManager.getInstance().removeAllCookies(ok->setup());
            }).show());
        wrap.addView(connection);
        wrap.addView(browser,new LinearLayout.LayoutParams(-1,0,1));
        root.addView(wrap);
        browser.loadUrl(origin+"/login");
    }
    private boolean same(Uri uri){return ("https".equals(uri.getScheme())&&origin.equals("https://"+uri.getEncodedAuthority()));}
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
            if(s.contains("dismiss")){v.dispatchKeyEvent(new KeyEvent(0,KeyEvent.KEYCODE_ESCAPE));v.dispatchKeyEvent(new KeyEvent(1,KeyEvent.KEYCODE_ESCAPE));}
            else if(s.contains("back") && v.canGoBack())v.goBack();
            else moveTaskToBack(true);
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
