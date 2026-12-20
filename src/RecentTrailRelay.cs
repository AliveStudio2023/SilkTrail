using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace SilkTrailLive {
 // Only the UI's explicit recent action creates an instance. No files, logs or browser permissions are written.
 internal sealed class RecentTrailRelay : IDisposable {
    internal const int Limit=50*1024*1024, LifetimeSeconds=35;
    const int RequestLimit=12, HeaderLimit=4096;
    readonly TcpListener listener;
    readonly string secret,expectedPath,host;
    readonly Stopwatch duration=Stopwatch.StartNew();
    volatile bool closed;
    internal string Fragment {get{return "#recent="+host.Substring(host.IndexOf(':')+1)+","+secret;}}
    internal RecentTrailRelay(byte[] bytes) {
       if(bytes==null||bytes.Length<1||bytes.Length>Limit)throw new ArgumentException("Invalid recent payload");
       var random=new byte[16];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(random);
       secret=BitConverter.ToString(random).Replace("-","").ToLowerInvariant();
       expectedPath="/silktrail-recent/"+secret;
       listener=new TcpListener(IPAddress.Loopback,0);
       listener.Server.ExclusiveAddressUse=true;
       try {
          listener.Start(4);
          host="127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
          new Thread(()=>Serve(bytes)){IsBackground=true,Name="SilkTrail one-time recent view"}.Start();
       } catch {listener.Stop();throw;}
    }
    public void Dispose() {
       if(closed)return;closed=true;
       try{listener.Stop();}catch(SocketException){}
    }
    bool Authorized(NetworkStream stream) {
       var header=new byte[HeaderLimit];int used=0;
       while(used<header.Length&&duration.Elapsed.TotalSeconds<LifetimeSeconds) {
          int b=stream.ReadByte();if(b<0)return false;
          if((b<32&&b!=13&&b!=10&&b!=9)||b>126)return false;
          header[used++]=(byte)b;
          if(used>=4&&header[used-4]==13&&header[used-3]==10&&header[used-2]==13&&header[used-1]==10) {
             var lines=Encoding.ASCII.GetString(header,0,used-4).Split(new[]{"\r\n"},StringSplitOptions.None);
             if(lines.Length>35||!String.Equals(lines[0],"GET "+expectedPath+" HTTP/1.1",StringComparison.Ordinal))return false;
             var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
             for(int i=1;i<lines.Length;i++) {
                int pos=lines[i].IndexOf(':');if(pos<1)return false;
                string name=lines[i].Substring(0,pos),v=lines[i].Substring(pos+1).Trim();
                if(map.ContainsKey(name))return false;
                map.Add(name,v);
             }
             string h,origin,mode,dest;
             return map.TryGetValue("Host",out h)&&h==host&&map.TryGetValue("Origin",out origin)&&origin=="null"&&
                 map.TryGetValue("Sec-Fetch-Mode",out mode)&&mode=="cors"&&map.TryGetValue("Sec-Fetch-Dest",out dest)&&dest=="empty"&&
                 !map.ContainsKey("Transfer-Encoding")&&!map.ContainsKey("Content-Length");
          }
       }
       return false;
    }
    static void Headers(NetworkStream stream,string s) {
       var b=Encoding.ASCII.GetBytes(s);stream.Write(b,0,b.Length);
    }
    void Serve(byte[] data) {
       int attempts=0;
       try {
          while(!closed&&attempts<RequestLimit&&duration.Elapsed.TotalSeconds<LifetimeSeconds) {
             if(!listener.Pending()){Thread.Sleep(35);continue;}
             attempts++;
             bool used=false;
             try{
                using(var client=listener.AcceptTcpClient()){
                   client.ReceiveTimeout=650;client.SendTimeout=2200;
                   using(var stream=client.GetStream()){
                      if(!Authorized(stream)){
                         Headers(stream,"HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
                         continue;
                      }
                      // Consume the one-time capability before the body (retrying a failed body needs another explicit click).
                      used=true;
                      listener.Stop();
                      Headers(stream,"HTTP/1.1 200 OK\r\nContent-Type: application/x-ndjson; charset=utf-8\r\nContent-Length: "+data.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)+
                           "\r\nAccess-Control-Allow-Origin: null\r\nVary: Origin\r\nX-Content-Type-Options: nosniff\r\nCache-Control: no-store, max-age=0\r\nPragma: no-cache\r\nConnection: close\r\n\r\n");
                      for(int i=0;i<data.Length&&!closed&&duration.Elapsed.TotalSeconds<LifetimeSeconds;i+=65536)stream.Write(data,i,Math.Min(65536,data.Length-i));
                   }
                }
             }catch(IOException){}catch(SocketException){}catch(ObjectDisposedException){}
             if(used)break;
          }
       }catch(SocketException){}catch(ObjectDisposedException){}
        finally{Dispose();Array.Clear(data,0,data.Length);}
    }
 }
}
