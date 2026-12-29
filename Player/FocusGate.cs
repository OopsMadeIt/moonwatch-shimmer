using System;
namespace Silvernight {
internal sealed class FocusGate {
 readonly IntPtr origin;
 internal bool Claimed{get;private set;}
 internal FocusGate(IntPtr window){origin=window;}
 internal bool Ignore(IntPtr current,IntPtr stage){
  if(current==IntPtr.Zero)return true;
  if(current==stage){Claimed=true;return true;}
  // A background launch does not imply that the user switched out of the splash.
  return !Claimed&&current==origin;
 }
 internal void HostVisible(){Claimed=true;}
}
}
