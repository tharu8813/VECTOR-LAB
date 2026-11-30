using System;
using System.Threading;
using VectorLab.Research;
using var bridge=new SpatialNativeVirtualFeedback();
if(!bridge.Open(true))throw new Exception(bridge.Message);
var deadline=DateTime.UtcNow.AddSeconds(2);
while(bridge.Poll()&&bridge.Last.State!=SpatialNativeVirtualFeedback.State.Ready&&DateTime.UtcNow<deadline)Thread.Sleep(1);
if(!bridge.Active||bridge.Last.State!=SpatialNativeVirtualFeedback.State.Ready)throw new Exception("Not ready: "+bridge.Message);
bridge.Update(1,-.125);
while(bridge.Poll()&&bridge.Last.LastWritten<1&&DateTime.UtcNow<deadline)Thread.Sleep(1);
if(!bridge.Active||bridge.Last.LastWritten!=1||bridge.Last.Normalized!=-.125)throw new Exception("P/Invoke command: "+bridge.Message);
while(bridge.Poll()&&DateTime.UtcNow<deadline)Thread.Sleep(1);
if(bridge.Active||bridge.Last.State!=SpatialNativeVirtualFeedback.State.Fault||bridge.Last.Reason!=4||bridge.Last.Normalized!=0)
    throw new Exception("Native expiry: "+bridge.Message);
Console.WriteLine("Native virtual managed interop PASS");

// Repeated managed open/close and new generation reset; no auto rearm.
for(int i=0;i<64;i++)
{
    if(!bridge.Open(true))throw new Exception("Reopen "+i+": "+bridge.Message);
    bridge.Close("Stress close");
    if(bridge.Active||bridge.ClosePending)throw new Exception("Close "+i+": "+bridge.Message);
    bridge.Close("Idempotent close");
}
Console.WriteLine("Native virtual managed 64-cycle reopen/close PASS");
