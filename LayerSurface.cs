using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Top-down BGRA shared between GDI+ and UpdateLayeredWindow. One allocation per
// window size. The native bitmap must outlive the Bitmap wrapper and its Graphics.
sealed class LayerSurface:IDisposable {
 [StructLayout(LayoutKind.Sequential, Pack=1)] struct Blend {public byte op,flags,alpha,format;}
 [StructLayout(LayoutKind.Sequential)] struct Header {
  public uint bytes; public int width,height; public ushort planes,bits;
  public uint compression,imageSize;public int dx,dy;public uint colors,important;
 }
 [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point origin,int key,ref Blend mix,int mode);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,uint usage,out IntPtr bits,IntPtr file,uint offset);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 IntPtr dc,handle,original;
 public Bitmap Image {get;private set;}
 public LayerSurface(Size size){
  try{
   dc=CreateCompatibleDC(IntPtr.Zero);
   if(dc==IntPtr.Zero)throw new Exception("Animation device unavailable");
   var info=new Header{bytes=(uint)Marshal.SizeOf(typeof(Header)),width=size.Width,height=-size.Height,planes=1,bits=32};
   IntPtr pixels;
   handle=CreateDIBSection(dc,ref info,0,out pixels,IntPtr.Zero,0);
   if(handle==IntPtr.Zero||pixels==IntPtr.Zero)throw new Exception("Animation bitmap unavailable");
   original=SelectObject(dc,handle);
   if(original==IntPtr.Zero)throw new Exception("Animation surface unavailable");
   Image=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,pixels);
  }catch{Dispose();throw;}
 }
 public void Show(IntPtr window,Point pos,byte opacity){
  var size=Image.Size;var origin=Point.Empty;var mix=new Blend{alpha=opacity,format=1};
  if(!UpdateLayeredWindow(window,IntPtr.Zero,ref pos,ref size,dc,ref origin,0,ref mix,2))throw new Exception("Animation update failed");
 }
 public void Dispose(){
  if(Image!=null){Image.Dispose();Image=null;}
  if(original!=IntPtr.Zero){SelectObject(dc,original);original=IntPtr.Zero;}
  if(handle!=IntPtr.Zero){DeleteObject(handle);handle=IntPtr.Zero;}
  if(dc!=IntPtr.Zero){DeleteDC(dc);dc=IntPtr.Zero;}
 }
}
