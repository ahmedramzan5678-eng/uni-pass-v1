package com.unipass.app;

import android.content.Context;
import android.graphics.Bitmap;
import java.io.*;
import java.util.Arrays;
import org.opencv.android.Utils;
import org.opencv.core.*;
import org.opencv.imgproc.Imgproc;
import org.opencv.objdetect.*;

// Calls are serialized on one worker. Only the signed model assets are copied to private storage.
final class LocalFace {
    private FaceDetectorYN finder;
    private FaceRecognizerSF model;
    private String asset(Context c,String name)throws IOException{
        File out=File.createTempFile("model-", ".onnx", c.getCacheDir());
        try(InputStream in=c.getAssets().open("face/"+name);OutputStream stream=new FileOutputStream(out)){
            byte[] buffer=new byte[65536];int n;
            while((n=in.read(buffer))!=-1)stream.write(buffer,0,n);
        }catch(IOException e){out.delete();throw e;}
        return out.getPath();
    }
    private void init(Context c)throws IOException{
        if(model!=null && finder!=null)return;
        System.loadLibrary("opencv_java4");
        String a=asset(c,"face_detection_yunet_2023mar.onnx");
        try{finder=FaceDetectorYN.create(a,"",new Size(480,640));}
        finally{new File(a).delete();}
        String b=asset(c,"face_recognition_sface_2021dec.onnx");
        try{model=FaceRecognizerSF.create(b,"");}
        finally{new File(b).delete();}
    }
    static void wipe(float[] v){if(v!=null)Arrays.fill(v,0f);}
    float[] extract(Context c,Bitmap frame)throws IOException{
        init(c);
        Mat rgba=new Mat(), bgr=new Mat(),faces=new Mat(),crop=new Mat(),feature=new Mat(),one=null;
        try{
            Utils.bitmapToMat(frame,rgba);
            Imgproc.cvtColor(rgba,bgr,Imgproc.COLOR_RGBA2BGR);
            finder.setInputSize(bgr.size());
            finder.detect(bgr,faces);
            if(faces.rows()!=1 || faces.get(0,2)[0]<72)return null;
            one=faces.row(0);
            model.alignCrop(bgr,one,crop);
            model.feature(crop,feature);
            if(feature.total()!=128 || feature.type()!=CvType.CV_32FC1)return null;
            float[] result=new float[128];
            feature.get(0,0,result);
            if(!Double.isFinite(similarity(result,result))){wipe(result);return null;}
            return result;
        }finally{
            if(one!=null)one.release();
            for(Mat m:new Mat[]{rgba,bgr,faces,crop,feature}){
                if(!m.empty())m.setTo(Scalar.all(0));
                m.release();
            }
        }
    }
    static double similarity(float[] a,float[] b){
        if(a==null||b==null||a.length!=128||b.length!=128)return Double.NaN;
        double dot=0,aa=0,bb=0;
        for(int i=0;i<a.length;i++){
            double x=a[i],y=b[i];dot+=x*y;aa+=x*x;bb+=y*y;
        }
        return aa>0 && bb>0 ? dot/Math.sqrt(aa*bb) : Double.NaN;
    }
}
