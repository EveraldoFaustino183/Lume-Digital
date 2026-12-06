using System.Buffers.Binary;
using System.Text;

namespace Lume.Protection.Core;

/// <summary>A DNS question extracted from a single-question query packet.</summary>
public sealed record DnsQuestion(
    string Name,
    ushort Type,
    ushort Class,
    int EndOffset);

/// <summary>
/// Minimal DNS wire helpers for the local filtering proof of concept. Queries that cannot be
/// safely parsed are rejected with FORMERR; this class does not inspect DNS response contents.
/// </summary>
public static class DnsPacketCodec
{
    private const int HeaderLength = 12;
    private const ushort QueryResponseFlag = 0x8000;
    private const ushort RecursionDesiredFlag = 0x0100;
    private const ushort CheckingDisabledFlag = 0x0010;
    private const ushort RecursionAvailableFlag = 0x0080;

    public static bool TryReadQuestion(ReadOnlySpan<byte> packet, out DnsQuestion? question)
    {
        question = null;
        if (packet.Length < HeaderLength ||
            (ReadUInt16(packet, 2) & QueryResponseFlag) != 0 ||
            ((ReadUInt16(packet, 2) >> 11) & 0x0F) != 0 ||
            ReadUInt16(packet, 4) != 1)
        {
            return false;
        }

        if (!TryReadName(packet, HeaderLength, out var name, out var nameEnd) ||
            nameEnd > packet.Length - 4)
        {
            return false;
        }

        question = new DnsQuestion(
            name,
            ReadUInt16(packet, nameEnd),
            ReadUInt16(packet, nameEnd + 2),
            nameEnd + 4);
        return true;
    }

    public static byte[] CreateBlockedResponse(ReadOnlySpan<byte> query) =>
        CreateErrorResponse(query, rcode: 3); // NXDOMAIN

    public static byte[] CreateServerFailureResponse(ReadOnlySpan<byte> query) =>
        CreateErrorResponse(query, rcode: 2); // SERVFAIL

    public static byte[] CreateFormatErrorResponse(ReadOnlySpan<byte> query) =>
        CreateErrorResponse(query, rcode: 1); // FORMERR

    private static byte[] CreateErrorResponse(ReadOnlySpan<byte> query, ushort rcode)
    {
        if (query.Length < HeaderLength)
        {
            return [];
        }

        var questionEnd = HeaderLength;
        var questionCount = (ushort)0;
        if (TryReadQuestion(query, out var question) && question is not null)
        {
            questionEnd = question.EndOffset;
            questionCount = 1;
        }

        var response = query[..questionEnd].ToArray();
        var queryFlags = ReadUInt16(query, 2);
        var flags = (ushort)(QueryResponseFlag | RecursionAvailableFlag | (queryFlags & RecursionDesiredFlag) |
            (queryFlags & CheckingDisabledFlag) | rcode);

        WriteUInt16(response, 2, flags);
        WriteUInt16(response, 4, questionCount);
        WriteUInt16(response, 6, 0);
        WriteUInt16(response, 8, 0);
        WriteUInt16(response, 10, 0);
        return response;
    }

    private static bool TryReadName(ReadOnlySpan<byte> packet, int start, out string name, out int endOffset)
    {
        name = string.Empty;
        endOffset = start;

        var labels = new List<string>();
        var visitedOffsets = new HashSet<int>();
        var cursor = start;
        var jumped = false;
        var expandedLength = 0;

        for (var steps = 0; steps < 128; steps++)
        {
            if (cursor >= packet.Length || !visitedOffsets.Add(cursor))
            {
                return false;
            }

            var labelLength = packet[cursor];
            if ((labelLength & 0xC0) == 0xC0)
            {
                if (cursor + 1 >= packet.Length)
                {
                    return false;
                }

                var pointer = ((labelLength & 0x3F) << 8) | packet[cursor + 1];
                if (pointer < HeaderLength || pointer >= packet.Length)
                {
                    return false;
                }

                if (!jumped)
                {
                    endOffset = cursor + 2;
                    jumped = true;
                }

                cursor = pointer;
                continue;
            }

            if ((labelLength & 0xC0) != 0 || labelLength > 63)
            {
                return false;
            }

            cursor++;
            if (labelLength == 0)
            {
                if (!jumped)
                {
                    endOffset = cursor;
                }

                name = string.Join('.', labels);
                return expandedLength <= 255;
            }

            if (cursor + labelLength > packet.Length)
            {
                return false;
            }

            var labelBytes = packet.Slice(cursor, labelLength);
            for (var index = 0; index < labelBytes.Length; index++)
            {
                if (labelBytes[index] is < 0x21 or > 0x7E)
                {
                    return false;
                }
            }

            labels.Add(Encoding.ASCII.GetString(labelBytes));
            expandedLength += labelLength + 1;
            if (expandedLength > 255)
            {
                return false;
            }

            cursor += labelLength;
        }

        return false;
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> buffer, int offset) =>
        BinaryPrimitives.ReadUInt16BigEndian(buffer.Slice(offset, sizeof(ushort)));

    private static void WriteUInt16(Span<byte> buffer, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(offset, sizeof(ushort)), value);
}
