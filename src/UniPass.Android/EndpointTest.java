package com.unipass.app;
class EndpointTest {
 public static void main(String[] args) {
  for(String host:new String[]{"192.168.1.50","10.0.2.2","172.16.0.4","172.31.4.2"})
   if(!Endpoint.origin(host).equals("https://"+host+":5443")) throw new AssertionError();
  for(String input:new String[]{"","127.0.0.1","8.8.8.8","10.1.2.300","192.168.00.1","10.0.2.2:80",
       "10.0.2.2@example.com","https://10.0.2.2","172.32.0.1","10.0.2.2/a","unipass.test","10.0.2.2#x"}){
    try { Endpoint.origin(input);throw new AssertionError(); } catch(IllegalArgumentException expected){}
  }
  System.out.println("Endpoint tests passed: 4 allowed, 12 rejected");
 }
}
