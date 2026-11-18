using System.IO.Pipelines;
using System.Numerics;
using System.Text;
using DotNext.Buffers.Binary;
using DotNext.IO;
using DotNext.IO.Pipelines;
using DotNext.Text;

namespace TIKSN.IO;

public static class BinaryIOExtensions
{
    public static ValueTask<T> ReadValueAsync<T>(
        this Stream source,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
        where T : IBinaryFormattable<T>
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.ReadAsync<T>(buffer, cancellationToken);
    }

    public static ValueTask<T> ReadValueAsync<T>(
        this PipeReader source,
        CancellationToken cancellationToken)
        where T : IBinaryFormattable<T>
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.ReadAsync<T>(cancellationToken);
    }

    public static ValueTask WriteValueAsync<T>(
        this Stream destination,
        T value,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
        where T : IBinaryFormattable<T>
    {
        ArgumentNullException.ThrowIfNull(destination);
        return destination.WriteAsync(value, buffer, cancellationToken);
    }

    public static async ValueTask WriteValueAsync<T>(
        this PipeWriter destination,
        T value,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
        where T : IBinaryFormattable<T>
    {
        ArgumentNullException.ThrowIfNull(destination);
        var stream = destination.AsStream(leaveOpen: true);
        await using (stream.ConfigureAwait(false))
        {
            await stream.WriteAsync(value, buffer, cancellationToken).ConfigureAwait(false);
        }
    }

    public static ValueTask<T> ReadIntegerAsync<T>(
        this Stream source,
        Memory<byte> buffer,
        bool littleEndian,
        CancellationToken cancellationToken)
        where T : IBinaryInteger<T>
    {
        ArgumentNullException.ThrowIfNull(source);
        return littleEndian
            ? source.ReadLittleEndianAsync<T>(buffer, cancellationToken)
            : source.ReadBigEndianAsync<T>(buffer, cancellationToken);
    }

    public static ValueTask<T> ReadIntegerAsync<T>(
        this PipeReader source,
        bool littleEndian,
        CancellationToken cancellationToken)
        where T : IBinaryInteger<T>
    {
        ArgumentNullException.ThrowIfNull(source);
        return littleEndian
            ? source.ReadLittleEndianAsync<T>(cancellationToken)
            : source.ReadBigEndianAsync<T>(cancellationToken);
    }

    public static ValueTask<T> ReadIntegerAsync<T>(
        this Stream source,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
        where T : IBinaryInteger<T>
        => source.ReadIntegerAsync<T>(buffer, littleEndian: true, cancellationToken);

    public static ValueTask<T> ReadIntegerAsync<T>(
        this PipeReader source,
        CancellationToken cancellationToken)
        where T : IBinaryInteger<T>
        => source.ReadIntegerAsync<T>(littleEndian: true, cancellationToken);

    public static ValueTask WriteIntegerAsync<T>(
        this Stream destination,
        T value,
        Memory<byte> buffer,
        bool littleEndian,
        CancellationToken cancellationToken)
        where T : IBinaryInteger<T>
    {
        ArgumentNullException.ThrowIfNull(destination);
        return littleEndian
            ? destination.WriteLittleEndianAsync(value, buffer, cancellationToken)
            : destination.WriteBigEndianAsync(value, buffer, cancellationToken);
    }

    public static ValueTask WriteIntegerAsync<T>(
        this Stream destination,
        T value,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
        where T : IBinaryInteger<T>
        => destination.WriteIntegerAsync(value, buffer, littleEndian: true, cancellationToken);

    public static async ValueTask WriteIntegerAsync<T>(
        this PipeWriter destination,
        T value,
        Memory<byte> buffer,
        bool littleEndian,
        CancellationToken cancellationToken)
        where T : IBinaryInteger<T>
    {
        ArgumentNullException.ThrowIfNull(destination);
        var stream = destination.AsStream(leaveOpen: true);
        await using (stream.ConfigureAwait(false))
        {
            if (littleEndian)
            {
                await stream.WriteLittleEndianAsync(value, buffer, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await stream.WriteBigEndianAsync(value, buffer, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public static ValueTask WriteIntegerAsync<T>(
        this PipeWriter destination,
        T value,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
        where T : IBinaryInteger<T>
        => destination.WriteIntegerAsync(value, buffer, littleEndian: true, cancellationToken);

    public static async ValueTask<string> ReadStringAsync(
        this Stream source,
        Encoding encoding,
        LengthFormat lengthFormat,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(encoding);
        using var characters = await source.DecodeAsync(
            new DecodingContext(encoding, reuseDecoder: false),
            lengthFormat,
            buffer,
            token: cancellationToken).ConfigureAwait(false);
        return new string(characters.Span);
    }

    public static async ValueTask<string> ReadStringAsync(
        this PipeReader source,
        Encoding encoding,
        LengthFormat lengthFormat,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(encoding);
        using var characters = await source.DecodeAsync(
            new DecodingContext(encoding, reuseDecoder: false),
            lengthFormat,
            token: cancellationToken).ConfigureAwait(false);
        return new string(characters.Span);
    }

    public static ValueTask<long> WriteStringAsync(
        this Stream destination,
        ReadOnlyMemory<char> value,
        Encoding encoding,
        LengthFormat? lengthFormat,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(encoding);
        return destination.EncodeAsync(
            value,
            new EncodingContext(encoding, reuseEncoder: false),
            lengthFormat,
            buffer,
            cancellationToken);
    }

    public static async ValueTask<long> WriteStringAsync(
        this PipeWriter destination,
        ReadOnlyMemory<char> value,
        Encoding encoding,
        LengthFormat? lengthFormat,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(encoding);
        var stream = destination.AsStream(leaveOpen: true);
        await using (stream.ConfigureAwait(false))
        {
            return await stream.EncodeAsync(
                value,
                new EncodingContext(encoding, reuseEncoder: false),
                lengthFormat,
                buffer,
                cancellationToken).ConfigureAwait(false);
        }
    }

    public static ValueTask WriteBufferAsync(
        this Stream destination,
        ReadOnlyMemory<byte> buffer,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(destination);
        return destination.WriteAsync(buffer, cancellationToken);
    }

    public static ValueTask<FlushResult> WriteBufferAsync(
        this PipeWriter destination,
        ReadOnlyMemory<byte> buffer,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(destination);
        return destination.WriteAsync(buffer, cancellationToken);
    }
}
