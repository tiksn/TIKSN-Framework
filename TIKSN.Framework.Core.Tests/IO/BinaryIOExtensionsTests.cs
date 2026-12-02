using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Pipelines;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DotNext.IO;
using Shouldly;
using TIKSN.IO;
using Xunit;

namespace TIKSN.Tests.IO;

public sealed class BinaryIOExtensionsTests
{
    [Fact]
    public async Task StreamIntegerRoundTripsInBigEndian()
    {
        using var stream = new MemoryStream();
        var buffer = new byte[sizeof(int)];
        var cancellationToken = TestContext.Current.CancellationToken;

        await stream.WriteIntegerAsync(0x10203040, buffer, littleEndian: false, cancellationToken: cancellationToken);
        stream.Position = 0;

        var value = await stream.ReadIntegerAsync<int>(
            buffer,
            littleEndian: false,
            cancellationToken: cancellationToken);

        value.ShouldBe(0x10203040);
        stream.ToArray().ShouldBe([0x10, 0x20, 0x30, 0x40]);
    }

    [Fact]
    public async Task StreamStringRoundTripsWithSpecifiedEncoding()
    {
        using var stream = new MemoryStream();
        var encoding = Encoding.Unicode;
        var buffer = new byte[128];
        var cancellationToken = TestContext.Current.CancellationToken;

        await stream.WriteStringAsync(
            "hello ∑".AsMemory(),
            encoding,
            LengthFormat.LittleEndian,
            buffer,
            cancellationToken);
        stream.Position = 0;

        var value = await stream.ReadStringAsync(encoding, LengthFormat.LittleEndian, buffer, cancellationToken);

        value.ShouldBe("hello ∑");
    }

    [Fact]
    public async Task PipeReaderAndWriterTransferStringAndInteger()
    {
        var pipe = new Pipe();
        var encoding = Encoding.UTF8;
        var buffer = new byte[128];
        var cancellationToken = TestContext.Current.CancellationToken;

        await pipe.Writer.WriteStringAsync(
            "pipe data".AsMemory(),
            encoding,
            LengthFormat.Compressed,
            buffer,
            cancellationToken);
        await pipe.Writer.WriteIntegerAsync(42, buffer, cancellationToken: cancellationToken);
        await pipe.Writer.CompleteAsync();

        var text = await pipe.Reader.ReadStringAsync(encoding, LengthFormat.Compressed, cancellationToken);
        var number = await pipe.Reader.ReadIntegerAsync<int>(cancellationToken: cancellationToken);

        text.ShouldBe("pipe data");
        number.ShouldBe(42);
        await pipe.Reader.CompleteAsync();
    }

    [Fact]
    public async Task BufferWritesPreserveBytes()
    {
        byte[] bytes = [1, 2, 3, 4];
        var cancellationToken = TestContext.Current.CancellationToken;
        using var stream = new MemoryStream();
        await stream.WriteBufferAsync(bytes, cancellationToken);
        stream.ToArray().ShouldBe(bytes);

        var pipe = new Pipe();
        await pipe.Writer.WriteBufferAsync(bytes, cancellationToken);
        await pipe.Writer.CompleteAsync();

        var result = await pipe.Reader.ReadAsync(cancellationToken);
        var received = new byte[(int)result.Buffer.Length];
        var offset = 0;
        foreach (var segment in result.Buffer)
        {
            segment.Span.CopyTo(received.AsSpan(offset));
            offset += segment.Length;
        }

        received.ShouldBe(bytes);
        pipe.Reader.AdvanceTo(result.Buffer.End);
        await pipe.Reader.CompleteAsync();
    }

    [Fact]
    public async Task IncompletePrimitiveInputThrowsEndOfStreamException()
    {
        using var stream = new MemoryStream([0x01]);
        var cancellationToken = TestContext.Current.CancellationToken;
        await Should.ThrowAsync<EndOfStreamException>(
            async () => await stream.ReadIntegerAsync<int>(
                new byte[sizeof(int)],
                cancellationToken: cancellationToken));
    }

    [Fact]
    [SuppressMessage(
        "xUnit",
        "xUnit1051",
        Justification = "A pre-canceled token is required to exercise cancellation.")]
    public async Task CanceledReadPreservesCancellation()
    {
        using var stream = new MemoryStream([0x01, 0x02, 0x03, 0x04]);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(
            async () => await stream.ReadIntegerAsync<int>(
                new byte[sizeof(int)],
                cancellationToken: cancellation.Token));
    }
}
