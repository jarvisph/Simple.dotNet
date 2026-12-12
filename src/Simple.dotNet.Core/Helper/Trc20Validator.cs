using System;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;

namespace Simple.Core.Helper
{
    public static class Trc20Validator
    {
        private const string Alphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";

        /// <summary>
        /// 校验是否为合法的 TRC-20 (TRON) 地址。
        /// 规则：34 位、T 开头、Base58 字符集、Base58Check 校验、首字节 0x41。
        /// </summary>
        public static bool IsValidAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return false;
            address = address.Trim();

            if (address.Length != 34) return false;
            if (address[0] != 'T') return false;
            if (address.Any(c => Alphabet.IndexOf(c) < 0)) return false;

            byte[] raw;
            try
            {
                raw = Base58Decode(address);
            }
            catch
            {
                return false;
            }

            // 25 字节 = 1 字节版本(0x41) + 20 字节地址 + 4 字节校验和
            if (raw.Length != 25) return false;
            if (raw[0] != 0x41) return false;

            byte[] payload = raw.Take(21).ToArray();
            byte[] checksum = raw.Skip(21).Take(4).ToArray();
            byte[] hash = DoubleSha256(payload).Take(4).ToArray();

            return hash.SequenceEqual(checksum);
        }

        private static byte[] DoubleSha256(byte[] data)
        {
            using var sha = SHA256.Create();
            return sha.ComputeHash(sha.ComputeHash(data));
        }

        private static byte[] Base58Decode(string input)
        {
            BigInteger n = BigInteger.Zero;
            foreach (char c in input)
            {
                int idx = Alphabet.IndexOf(c);
                if (idx < 0) throw new FormatException($"非法 Base58 字符: {c}");
                n = n * 58 + idx;
            }

            // 前导 '1' 对应前导 0x00
            int pad = 0;
            while (pad < input.Length && input[pad] == '1') pad++;

            byte[] body = n.IsZero ? Array.Empty<byte>() : n.ToByteArray(isUnsigned: true, isBigEndian: true);

            byte[] result = new byte[pad + body.Length];
            Array.Copy(body, 0, result, pad, body.Length);
            return result;
        }
    }
}
