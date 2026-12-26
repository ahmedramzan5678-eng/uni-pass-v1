package com.unipass.app;

import com.google.zxing.*;
import com.google.zxing.common.*;
import com.google.zxing.qrcode.*;
import java.util.Arrays;

final class DemoQr {
    static int[] pixels(int edge)throws WriterException{
        BitMatrix bits=new QRCodeWriter().encode(TapProtocol.QR,BarcodeFormat.QR_CODE,edge,edge);
        int[] pix=new int[edge*edge];
        for(int y=0;y<edge;y++)for(int x=0;x<edge;x++)pix[y*edge+x]=bits.get(x,y)?0xff121023:0xffffffff;
        return pix;
    }
    static boolean scan(int[] pixels,int w,int h){
        try{
            BinaryBitmap b=new BinaryBitmap(new HybridBinarizer(new RGBLuminanceSource(w,h,pixels)));
            return TapProtocol.QR.equals(new QRCodeReader().decode(b).getText());
        }catch(ReaderException e){return false;}
        finally{Arrays.fill(pixels,0);}
    }
}
