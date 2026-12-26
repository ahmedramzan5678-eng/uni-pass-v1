package com.unipass.app;

import android.app.Activity;
import android.view.TextureView;
import android.graphics.SurfaceTexture;
import android.hardware.Camera;
import java.io.IOException;
import java.util.List;

// Portrait, foreground-only preview. Take a single in-memory frame on explicit request.
@SuppressWarnings("deprecation")
final class Preview extends TextureView implements TextureView.SurfaceTextureListener {
    private Camera unit;
    private final boolean front;
    private final Runnable error,ready;
    private boolean closed, live;
    Preview(Activity a,boolean isFront,Runnable onError,Runnable onReady){
        super(a);front=isFront;error=onError;ready=onReady;
        setSurfaceTextureListener(this);
    }
    public void onSurfaceTextureAvailable(SurfaceTexture texture,int width,int height){
        if(closed)return;
        try{
            Camera.CameraInfo info=new Camera.CameraInfo();
            int id=0;
            for(;id<Camera.getNumberOfCameras();id++){
                Camera.getCameraInfo(id,info);
                if(info.facing==(front?Camera.CameraInfo.CAMERA_FACING_FRONT:Camera.CameraInfo.CAMERA_FACING_BACK))break;
            }
            if(id==Camera.getNumberOfCameras())throw new IOException();
            unit=Camera.open(id);
            Camera.Parameters params=unit.getParameters();
            Camera.Size best=null;
            double cost=Double.MAX_VALUE;
            for(Camera.Size size:params.getSupportedPreviewSizes()){
                double d=Math.abs((double)size.width/size.height-4.0/3.0)*3000+Math.abs(size.width-960);
                if(d<cost){cost=d;best=size;}
            }
            if(best!=null)params.setPreviewSize(best.width,best.height);
            List<String> modes=params.getSupportedFocusModes();
            if(modes!=null && modes.contains(Camera.Parameters.FOCUS_MODE_CONTINUOUS_PICTURE))
                params.setFocusMode(Camera.Parameters.FOCUS_MODE_CONTINUOUS_PICTURE);
            unit.setParameters(params);
            int rotation=((Activity)getContext()).getWindowManager().getDefaultDisplay().getRotation()*90;
            unit.setDisplayOrientation(front?(720-info.orientation-rotation)%360:(360+info.orientation-rotation)%360);
            unit.setPreviewTexture(texture);
            unit.setErrorCallback((code,camera)->{if(!closed){stop();error.run();}});
            unit.startPreview();
        }catch(IOException|RuntimeException e){stop();error.run();}
    }
    void stop(){
        closed=true;
        if(unit!=null){
            try{unit.setErrorCallback(null);unit.stopPreview();}catch(RuntimeException ignored){}
            unit.release();unit=null;
        }
    }
    public void onSurfaceTextureUpdated(SurfaceTexture t){
        if(!closed&&!live){live=true;ready.run();}
    }
    public void onSurfaceTextureSizeChanged(SurfaceTexture t,int w,int h){}
    public boolean onSurfaceTextureDestroyed(SurfaceTexture t){stop();return true;}
}
