package com.unipass.app;

import java.util.Arrays;
import com.google.zxing.BarcodeFormat;
import com.google.zxing.qrcode.QRCodeWriter;
import com.google.zxing.common.BitMatrix;

public final class TapTest {
    static int checks;
    static void check(boolean ok){
        ++checks;
        if(!ok)throw new AssertionError("Failed tap check "+checks);
    }
    public static void main(String[] args)throws Exception{
        TapProtocol.Card card=new TapProtocol.Card();
        byte[] select=TapProtocol.SELECT,req=TapProtocol.request(),other=TapProtocol.request();
        check(!Arrays.equals(req,other));
        check(!Arrays.equals(card.exchange(false,select),TapProtocol.success()));
        check(!TapProtocol.accepts(req,card.exchange(true,req)));
        check(Arrays.equals(card.exchange(true,select),TapProtocol.success()));
        byte[] reply=card.exchange(true,req);
        check(TapProtocol.accepts(req,reply));
        check(!TapProtocol.accepts(other,reply));
        check(!TapProtocol.accepts(req,card.exchange(true,req)));
        check(!TapProtocol.accepts(req,Arrays.copyOf(reply,reply.length-1)));
        for(int i=0;i<reply.length;i++){
            byte[] broken=reply.clone();broken[i]^=1;check(!TapProtocol.accepts(req,broken));
        }
        check(Arrays.equals(card.exchange(true,Arrays.copyOf(select,14)),TapProtocol.success()));
        card.reset();
        check(!TapProtocol.accepts(req,card.exchange(true,req)));
        card.exchange(true,select);
        check(!TapProtocol.accepts(req,card.exchange(false,req)));
        check(card.exchange(true,null).length==2);
        for(int i=0;i<26;i++){
            byte[] broken=Arrays.copyOf(req,i);
            card.exchange(true,select);
            if(i!=22)check(card.exchange(true,broken).length==2);
        }
        TapProtocol.Session s=new TapProtocol.Session();
        check(!s.compare(1,123));
        check(!s.begin("OTHER",1000));
        check(s.begin("NFC",1000));check(s.left(1000)==90);
        check(!s.begin("QR",1200));
        check(!s.compare(1,91000));check(s.recorded()==null);
        check(s.begin("NFC",92000));check(!s.compare(0.25,93000));
        check(s.begin("QR",94000));check(s.compare(0.8,94001));
        check("QR".equals(s.recorded()));check(!s.begin("NFC",95000));check(!s.compare(1,95000));
        s=new TapProtocol.Session();
        for(double d:new double[]{Double.NaN,Double.NEGATIVE_INFINITY,1.5,-0.7,0.4999}){
            check(s.begin("NFC",1));check(!s.compare(d,2));
        }
        check(!s.begin("NFC",3));check(s.recorded()==null);
        float[] a=new float[128],b=new float[128];
        check(Double.isNaN(LocalFace.similarity(a,b)));
        a[3]=2;b[3]=9;check(LocalFace.similarity(a,b)==1);
        b[3]=0;b[12]=1;check(LocalFace.similarity(a,b)==0);
        LocalFace.wipe(a);check(a[3]==0);
        int[] pix=DemoQr.pixels(512);
        check(DemoQr.scan(pix,512,512));check(pix[0]==0);
        BitMatrix wrong=new QRCodeWriter().encode("unrelated",BarcodeFormat.QR_CODE,512,512);
        for(int i=0;i<pix.length;i++)pix[i]=wrong.get(i%512,i/512)?0xff000000:0xffffffff;
        check(!DemoQr.scan(pix,512,512));
        check(!DemoQr.scan(new int[480*640],480,640));
        System.out.println("Passed "+checks+" protocol, QR, face math and attendance assertions");
    }
}
