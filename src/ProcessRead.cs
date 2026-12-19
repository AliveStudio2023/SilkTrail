// Adapted for one game build from asr (4732a4c1...), Unity Mono V3 PE x64.
// Copyright/credits: see ASR-LICENSE-MIT.txt. Runtime reads are ordinary PROCESS_VM_READ.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace SilkTrailLive {
internal sealed class ProcessRead : IDisposable {
 const string Game="Hollow Knight Silksong";
 // Only a conventional Steam install or an explicitly chosen local game directory.
 static string ExpectedSteamExe() {
   try{
     var root=Environment.GetEnvironmentVariable("SILKTRAIL_GAME_DIR");
     if(String.IsNullOrWhiteSpace(root)){
       var pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
       if(String.IsNullOrWhiteSpace(pf))return null;
       root=Path.Combine(pf,@"Steam\steamapps\common\Hollow Knight Silksong");
     }
     // No UNC or device namespace, or a drive-relative path; targeted local Windows build only.
     if(root.Length<3||!Char.IsLetter(root[0])||root[1]!=':'||(root[2]!='\\'&&root[2]!='/'))return null;
     return Path.Combine(Path.GetFullPath(root),Game+".exe");
   }catch(ArgumentException){return null;}catch(IOException){return null;}catch(NotSupportedException){return null;}catch(System.Security.SecurityException){return null;}
 }
 const string MonoName="mono-2.0-bdwgc.dll";
 const uint Query=0x1000,VmRead=0x10;
 const int MonoAssemblies=0x740f90;
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct MOD {
   public uint size, moduleId, processId, globalUsage, procUsage; public IntPtr baseAddress; public uint imageSize; public IntPtr module;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] public string name;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string path;
 }
 [DllImport("kernel32",SetLastError=true)] static extern IntPtr OpenProcess(uint access,bool inherit,int id);
 [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool QueryFullProcessImageName(IntPtr h,uint f,StringBuilder b,ref int n);
 [DllImport("kernel32",SetLastError=true)] static extern bool GetProcessTimes(IntPtr h,out long creation,out long exit,out long kernel,out long user);
 [DllImport("kernel32",SetLastError=true)] static extern bool GetExitCodeProcess(IntPtr h,out uint status);
 static bool Running(IntPtr h){uint c;return GetExitCodeProcess(h,out c)&&c==259;}
 [DllImport("kernel32",SetLastError=true)] static extern bool ReadProcessMemory(IntPtr p,IntPtr addr,[Out] byte[] bytes,UIntPtr size,out UIntPtr read);
 [DllImport("kernel32",SetLastError=true)] static extern IntPtr CreateToolhelp32Snapshot(uint flags,int pid);
 [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool Module32First(IntPtr h,ref MOD m);
 [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool Module32Next(IntPtr h,ref MOD m);

 IntPtr process; public readonly int Pid; public readonly long Birth;
 public readonly long AssemblyList;
 ProcessRead(IntPtr process,int pid,long birth,long a){this.process=process;Pid=pid;Birth=birth;AssemblyList=a;}
 static string Fingerprint(string path){using(var f=File.OpenRead(path))using(var h=SHA256.Create()){return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}}
 static long cacheBirth;static int cachePid;static readonly Dictionary<string,string> fingerprints=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 static bool Match(string path,string expect){
   string sha;if(!fingerprints.TryGetValue(path,out sha)){sha=Fingerprint(path);fingerprints[path]=sha;}
   return sha==expect;
 }
 public static ProcessRead TryAttach(out string status){
   status="等待《丝之歌》启动";var all=Process.GetProcessesByName(Game);
   if(all.Length!=1){foreach(var x in all)x.Dispose();if(all.Length>1)status="发现多个同名进程，未读取";return null;}
   int id;using(var p=all[0]){id=p.Id;}
   var h=OpenProcess(Query|VmRead,false,id);
   if(h==IntPtr.Zero){status="系统不允许只读访问，未读取";return null;}
   try{
    long born,stop,k,u;var pth=new StringBuilder(512);int len=pth.Capacity;
    if(!GetProcessTimes(h,out born,out stop,out k,out u)||!Running(h)||!QueryFullProcessImageName(h,0,pth,ref len))return null;
    string exe=pth.ToString(); if(born!=cacheBirth || id!=cachePid){fingerprints.Clear();cacheBirth=born;cachePid=id;}
    if(!exe.Equals(ExpectedSteamExe(),StringComparison.OrdinalIgnoreCase)){status="不匹配已配置的 Steam 游戏位置，未读取；自定义目录需设置 SILKTRAIL_GAME_DIR";return null;}
    string root=Path.GetDirectoryName(exe);
    string mono=Path.Combine(root,@"MonoBleedingEdge\EmbedRuntime\"+MonoName);
    if(!Match(exe,"8ccda7d9009d457f8f62fbe77a7853b82d8f2ea499c0ae84218ebf8ecaa69f8d")||
       !Match(Path.Combine(root,@"Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll"),"fa5ed2cdba017d457c745a4181eaf6573165eaf6a2b1d4ba2c80f6f9318a13d4")||
       !Match(mono,"c9c3d552f0e2abaa19d7233e9595290ae10812642a13486a94bcf3d8f7a6e365")){
       status="游戏或运行库版本不同，已停止；此源代码版只支持已知 Windows Steam 1.1.33404";return null;}
    IntPtr snap=CreateToolhelp32Snapshot(0x8,id);
    if(snap==new IntPtr(-1)){status="等待 Mono 模块加载";return null;}
    long a=0;
    try{var m=new MOD();m.size=(uint)Marshal.SizeOf(typeof(MOD));if(Module32First(snap,ref m))do{
      if(m.name.Equals(MonoName,StringComparison.OrdinalIgnoreCase)&&m.path.Equals(mono,StringComparison.OrdinalIgnoreCase)&&m.imageSize>MonoAssemblies+8){a=m.baseAddress.ToInt64();break;}
    }while(Module32Next(snap,ref m));}finally{CloseHandle(snap);}
    if(a==0){status="等待对应的 Mono 模块加载";return null;}
    long born2;if(!GetProcessTimes(h,out born2,out stop,out k,out u)||born2!=born||!Running(h))return null;
    var result=new ProcessRead(h,id,born,a+MonoAssemblies);h=IntPtr.Zero;
    try{if(result.Hex(a+0xb4ed8,7)!="48-8B-0D-B1-C0-68-00"){status="运行中的 Mono 模块与已核验版本不同";result.Dispose();return null;}}
    catch(IOException){status="Mono 尚不可读";result.Dispose();return null;}
    status="正在等待可验证的游戏画面";return result;
   }catch(IOException){status="无法核验游戏安装文件，未读取";return null;}
    catch(UnauthorizedAccessException){status="没有读取权限，未读取";return null;}
    finally{if(h!=IntPtr.Zero)CloseHandle(h);}
 }
 public bool Alive{get{long b,e,k,u;return process!=IntPtr.Zero&&GetProcessTimes(process,out b,out e,out k,out u)&&b==Birth&&Running(process);}}
 public byte[] Bytes(long a,int n){
   if(process==IntPtr.Zero||a<0x10000||a>0x7fffffffffffL||n<1||n>524288)throw new IOException("read range");
   var b=new byte[n];UIntPtr got;
   if(!ReadProcessMemory(process,new IntPtr(a),b,(UIntPtr)n,out got)||got.ToUInt64()!=(ulong)n)throw new IOException("unreadable game fields");
   return b;
 }
 public string Hex(long a,int n){return BitConverter.ToString(Bytes(a,n));}
 public long Ptr(long a){var v=BitConverter.ToInt64(Bytes(a,8),0);if(v!=0&&(v<0x10000||v>0x7fffffffffffL))throw new IOException("invalid object");return v;}
 public int Int(long a){return BitConverter.ToInt32(Bytes(a,4),0);}
 public float Single(long a){return BitConverter.ToSingle(Bytes(a,4),0);}
 public bool Bool(long a){int x=Bytes(a,1)[0];if(x>1)throw new IOException("invalid value");return x==1;}
 public string MetaName(long a){if(a<0x10000)return "";var b=Bytes(a,128);int n=Array.IndexOf(b,(byte)0);return n>=0?Encoding.UTF8.GetString(b,0,n):"";}
 public string ManagedString(long a,int max){
   if(a==0)return null;int n=Int(a+0x10);if(n<0||n>max)throw new IOException("invalid string");
   return n==0?"":Encoding.Unicode.GetString(Bytes(a+0x14,2*n));
 }
 public void Dispose(){if(process!=IntPtr.Zero){CloseHandle(process);process=IntPtr.Zero;}}
}
}