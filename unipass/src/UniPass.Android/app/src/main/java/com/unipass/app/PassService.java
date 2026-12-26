package com.unipass.app;

import android.nfc.cardemulation.HostApduService;
import android.os.Bundle;

public final class PassService extends HostApduService {
    private static final TapProtocol.Card card=new TapProtocol.Card();
    private static boolean showing;
    private static long reads;
    static synchronized void show(boolean enabled){showing=enabled;card.reset();}
    static synchronized long count(){return reads;}
    @Override public byte[] processCommandApdu(byte[] command, Bundle extras){
        synchronized(PassService.class){
            byte[] response=card.exchange(showing,command);
            if(response.length>2)reads++;
            return response;
        }
    }
    @Override public void onDeactivated(int reason){card.reset();}
}
