package com.unipass.app;

final class Endpoint {
    private Endpoint() {}
    static String origin(String input) {
        String host = input.trim();
        String[] p = host.split("[.]", -1);
        if (p.length != 4) throw new IllegalArgumentException();
        int[] ip = new int[4];
        for (int i=0; i<4; i++) {
            if (!p[i].matches("0|[1-9][0-9]{0,2}") || (ip[i]=Integer.parseInt(p[i]))>255)
                throw new IllegalArgumentException();
        }
        if (!(ip[0]==10 || ip[0]==172 && ip[1]>=16 && ip[1]<=31 ||
            ip[0]==192 && ip[1]==168)) throw new IllegalArgumentException();
        return "https://" + host + ":5443";
    }
}
