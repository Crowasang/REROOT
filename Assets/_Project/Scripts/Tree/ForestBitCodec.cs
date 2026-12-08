using System;
using System.Collections.Generic;

// 쓰러짐 비트 압축(런 길이). 사람들은 모여서 베므로 쓰러진 비트는 뭉쳐 있고, 같은 바이트가 길게 이어진다.
// 형식: 가변 길이 머리(7비트씩) h. h가 짝수면 다음 1바이트를 h/2번 반복, 홀수면 다음 h/2바이트를 그대로.
public static class ForestBitCodec
{
    private const int MIN_RUN = 3;

    public static byte[] Encode(byte[] _bits)
    {
        var _output = new List<byte>(64);
        int _literalStart = 0;
        int _i = 0;
        while (_i < _bits.Length)
        {
            int _run = 1;
            while (_i + _run < _bits.Length && _bits[_i + _run] == _bits[_i])
            {
                _run++;
            }

            if (_run < MIN_RUN)
            {
                _i += _run;
                continue;
            }

            WriteLiteral(_output, _bits, _literalStart, _i - _literalStart);
            WriteHeader(_output, (long)_run << 1);
            _output.Add(_bits[_i]);
            _i += _run;
            _literalStart = _i;
        }

        WriteLiteral(_output, _bits, _literalStart, _bits.Length - _literalStart);
        return _output.ToArray();
    }

    /// <summary>압축을 푼다. 결과는 항상 _byteLength 바이트이고, 넘치는 내용은 버린다.</summary>
    public static byte[] Decode(byte[] _encoded, int _byteLength)
    {
        byte[] _bits = new byte[_byteLength];
        int _read = 0;
        int _write = 0;
        while (_read < _encoded.Length && _write < _byteLength)
        {
            long _header = ReadHeader(_encoded, ref _read);
            int _length = (int)Math.Min(_header >> 1, _byteLength - _write);
            if ((_header & 1) == 0)
            {
                if (_read >= _encoded.Length)
                {
                    break;
                }

                byte _value = _encoded[_read++];
                for (int _k = 0; _k < _length; _k++)
                {
                    _bits[_write++] = _value;
                }
            }
            else
            {
                int _available = Math.Min(_length, _encoded.Length - _read);
                Array.Copy(_encoded, _read, _bits, _write, _available);
                _read += (int)Math.Min(_header >> 1, _encoded.Length - _read);
                _write += _available;
            }
        }

        return _bits;
    }

    private static void WriteLiteral(List<byte> _output, byte[] _bits, int _start, int _count)
    {
        if (_count <= 0)
        {
            return;
        }

        WriteHeader(_output, ((long)_count << 1) | 1);
        for (int _k = 0; _k < _count; _k++)
        {
            _output.Add(_bits[_start + _k]);
        }
    }

    private static void WriteHeader(List<byte> _output, long _value)
    {
        while (_value >= 0x80)
        {
            _output.Add((byte)(_value | 0x80));
            _value >>= 7;
        }

        _output.Add((byte)_value);
    }

    private static long ReadHeader(byte[] _encoded, ref int _read)
    {
        long _value = 0;
        int _shift = 0;
        while (_read < _encoded.Length && _shift < 63)
        {
            byte _byte = _encoded[_read++];
            _value |= (long)(_byte & 0x7F) << _shift;
            if ((_byte & 0x80) == 0)
            {
                break;
            }

            _shift += 7;
        }

        return _value;
    }
}
