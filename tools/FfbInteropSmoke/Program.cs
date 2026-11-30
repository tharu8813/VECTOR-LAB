using System;
using System.Diagnostics;
using System.Threading;
using VectorLab.Research;

using var bridge=new SpatialNativeVirtualFeedback();
const int maxAttempts=3;
const double expected=-.125;
var timeout=TimeSpan.FromSeconds(2);

bool CleanExpiry()=>!bridge.Active&&!bridge.ClosePending&&
    bridge.Last.State==SpatialNativeVirtualFeedback.State.Fault&&bridge.Last.Reason==4&&
    bridge.Last.Result==0&&bridge.Last.CleanupErrors==0&&bridge.Last.Normalized==0;

bool verified=false;
for(int attempt=1;attempt<=maxAttempts;attempt++)
{
    if(!bridge.Open(true))throw new Exception("Open: "+bridge.Message);
    var timer=Stopwatch.StartNew();
    while(bridge.Poll()&&bridge.Last.State!=SpatialNativeVirtualFeedback.State.Ready&&timer.Elapsed<timeout)
        Thread.Sleep(1);
    if(!bridge.Active||bridge.Last.State!=SpatialNativeVirtualFeedback.State.Ready)
    {
        if(!CleanExpiry()||bridge.Last.LastWritten!=0)throw new Exception("Not ready: "+bridge.Message);
        Console.WriteLine($"Attempt {attempt}: clean expiry before ready was observed; elapsed_ms={timer.Elapsed.TotalMilliseconds:F1}");
        continue;
    }
    double readyMs=timer.Elapsed.TotalMilliseconds;
    timer.Restart();
    bridge.Update(1,expected);
    bool observed=false;
    while(bridge.Active&&timer.Elapsed<timeout)
    {
        if(!bridge.Poll())break;
        var sample=bridge.Last;
        if(sample.LastWritten>1||(sample.Normalized!=0&&sample.Normalized!=expected))
            throw new Exception("Unexpected native command sample");
        if(sample.State==SpatialNativeVirtualFeedback.State.Ready&&sample.LastWritten==1&&sample.Normalized==expected)
        {observed=true;break;}
        Thread.Sleep(1);
    }
    if(!observed)
    {
        // Hosted Windows may deschedule either thread or JIT the first P/Invoke
        // past the 100 ms lease. Retry only a clean, zero-output expiry, never
        // an ABI, submit, permission, cleanup, value or timeout failure.
        if(!CleanExpiry()||bridge.Last.LastWritten>1)throw new Exception("P/Invoke command: "+bridge.Message);
        Console.WriteLine($"Attempt {attempt}: clean expiry before live command observation; ready_ms={readyMs:F1}, command_ms={timer.Elapsed.TotalMilliseconds:F1}, last_written={bridge.Last.LastWritten}");
        continue;
    }
    Console.WriteLine($"Attempt {attempt}: live command observed; ready_ms={readyMs:F1}, command_ms={timer.Elapsed.TotalMilliseconds:F1}");
    // Separate deadline for the negative test. Do not send another command:
    // the production 100 ms lease must expire and cleanup must leave zero.
    timer.Restart();
    while(bridge.Poll()&&timer.Elapsed<timeout)Thread.Sleep(1);
    if(!CleanExpiry()||bridge.Last.LastWritten!=1)
        throw new Exception("Native expiry: "+bridge.Message);
    verified=true;break;
}
if(!verified)throw new Exception("Native interop: no live command observed in three fresh sessions");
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
