using System.Buffers.Binary;
using System.Text.Json;

namespace GeoPreviewer.Automation.Contracts;

public sealed record AttachmentRequest(string Operation, string Arguments)
{
    public const string Prefix = "GeoPreviewer.Attach.v1.";
    public const int MaxRequest = 4 * 1024 * 1024;
    public const int MaxResponse = 96 * 1024 * 1024;

    public static async Task WriteAsync<T>(Stream stream, T value, int limit, CancellationToken token)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        if (bytes.Length > limit) throw new InvalidDataException("Attachment message exceeds limit.");
        var header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, bytes.Length);
        await stream.WriteAsync(header, token);
        await stream.WriteAsync(bytes, token);
    }

    public static async Task<T> ReadAsync<T>(Stream stream, int limit, CancellationToken token)
    {
        var header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length <= 0 || length > limit) throw new InvalidDataException("Invalid attachment message length.");
        var bytes = new byte[length];
        await stream.ReadExactlyAsync(bytes, token);
        return JsonSerializer.Deserialize<T>(bytes) ?? throw new InvalidDataException("Empty attachment message.");
    }
}
