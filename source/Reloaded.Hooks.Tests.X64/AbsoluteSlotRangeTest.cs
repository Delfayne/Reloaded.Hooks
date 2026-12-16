using System;
using Reloaded.Hooks.Internal;
using Reloaded.Hooks.Internal.Testing;
using Reloaded.Hooks.Tools;
using Xunit;

namespace Reloaded.Hooks.Tests.X64;

/// <summary>
/// Checks that an x64 absolute jump or call assembles to <see cref="ExpectedLength"/> bytes even when a buffer at or above
/// <see cref="HighRangeMin"/> is the first one available for its pointer slot.
/// Previously, when above 0x80000000, the jump would be 8 bytes and would overwrite the
/// instruction after a hook that only reserved 7 bytes.
/// </summary>
public class AbsoluteSlotRangeTest : IDisposable
{
    private const uint HighRangeMin = 0x80000000;
    private const int HighBufferRequestSize = 64;
    private const int ExpectedLength = 7;

    // Only stored in the pointer slot. This jump or call is never executed.
    private const uint Target = 0x12345678;

    private MemoryBuffer _highBuffer;
    private int _originalIndex;

    public AbsoluteSlotRangeTest()
    {
        // A slot in this range is what makes the jump or call 8 bytes, so the bug only shows up here.
        _highBuffer = UtilitiesTesting.FindOrCreateBufferFirst(HighBufferRequestSize, HighRangeMin, UInt32.MaxValue, out _originalIndex);
    }

    // Clean up our changes to the global buffer list for test isolation.
    public void Dispose()
    {
        UtilitiesTesting.RestoreBuffer(_highBuffer, _originalIndex);
    }

    [Fact]
    public void HighBufferAbsoluteJump()
    {
        AssertHighBufferFits();

        byte[] jump = Utilities.AssembleAbsoluteJump(Target, true);

        Assert.True(jump.Length == ExpectedLength,
            $"Expected a {ExpectedLength}-byte absolute jump but got {jump.Length} bytes: {BitConverter.ToString(jump).Replace('-', ' ')}");
    }

    [Fact]
    public void HighBufferAbsoluteCall()
    {
        AssertHighBufferFits();

        byte[] call = Utilities.Assembler.Assemble(new[] { "use64", Utilities.GetAbsoluteCallMnemonics(Target, true) });

        Assert.True(call.Length == ExpectedLength,
            $"Expected a {ExpectedLength}-byte absolute call but got {call.Length} bytes: {BitConverter.ToString(call).Replace('-', ' ')}");
    }

    // Ensure we set the test up correctly.
    private void AssertHighBufferFits()
    {
        Assert.True(_highBuffer.CanFit(HighBufferRequestSize, HighRangeMin, UInt32.MaxValue),
            $"buffer 0x{(ulong)_highBuffer.BaseAddress:X} to 0x{(ulong)_highBuffer.EndAddress:X} " +
            $"(write pointer 0x{(ulong)_highBuffer.WritePointer:X}) has no {HighBufferRequestSize} free bytes between " +
            $"0x{HighRangeMin:X} and 0x{UInt32.MaxValue:X}.");
    }
}
