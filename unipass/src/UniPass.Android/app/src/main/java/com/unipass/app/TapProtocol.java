package com.unipass.app;

import java.util.Arrays;
import java.nio.charset.StandardCharsets;
import java.security.SecureRandom;

// One public fictional pass. A transaction nonce correlates replies, it does not authenticate people.
final class TapProtocol {
    static final String QR="UNIPASS/DEMO/1/DEMO-0001";
    static final byte[] SELECT={0, (byte)0xA4,4,0,9,(byte)0xF0,85,78,73,80,65,83,83,1,0};
    private static final byte[] PREFIX={ (byte)0x80,0x42,0,0,16 };
    private static final byte[] PASS=QR.getBytes(StandardCharsets.US_ASCII);
    static byte[] success(){return new byte[]{(byte)0x90,0};}
    static byte[] request(){
        byte[] nonce=new byte[16];
        new SecureRandom().nextBytes(nonce);
        byte[] command=Arrays.copyOf(PREFIX,22);
        System.arraycopy(nonce,0,command,5,16);
        return command;
    }
    private static boolean valid(byte[] b){
        return b!=null && b.length==22 && b[21]==0 && Arrays.equals(Arrays.copyOf(b,5),PREFIX);
    }
    private static byte[] answer(byte[] b){
        byte[] out=Arrays.copyOf(PASS,PASS.length+18);
        System.arraycopy(b,5,out,PASS.length,16);
        out[out.length-2]=(byte)0x90;
        return out;
    }
    static boolean accepts(byte[] command,byte[] reply){
        return valid(command)&&Arrays.equals(answer(command),reply);
    }
    static final class Card {
        private boolean selected;
        synchronized void reset(){selected=false;}
        synchronized byte[] exchange(boolean visible,byte[] in){
            boolean ready=selected;
            selected=false;
            if(!visible)return new byte[]{0x69,(byte)0x85};
            if(Arrays.equals(in,SELECT)||Arrays.equals(in,Arrays.copyOf(SELECT,14))){
                selected=true;
                return success();
            }
            if(ready && valid(in))return answer(in);
            return new byte[]{0x6A,(byte)0x82};
        }
    }
    static final class Session {
        private long until;
        private int fails;
        private String source, receipt;
        boolean begin(String method,long now){
            if(receipt!=null||fails>=5||waiting(now)||!("NFC".equals(method)||"QR".equals(method)))return false;
            source=method;until=now+90000;return true;
        }
        boolean waiting(long now){return source!=null && now<until;}
        int left(long now){return waiting(now)?(int)((until-now+999)/1000):0;}
        boolean compare(double score,long now){
            if(!waiting(now))return false;
            if(Double.isFinite(score)&&score>=0.50&&score<=1.00001)receipt=source;
            else fails++;
            cancel();
            return receipt!=null;
        }
        int failures(){return fails;}
        String recorded(){return receipt;}
        void cancel(){source=null;until=0;}
    }
}
