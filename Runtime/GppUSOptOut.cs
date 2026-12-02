using System;
using System.Collections.Generic;

namespace RiseOn.Consent {
    /// <summary>
    /// Reads, from the IAB GPP string a CMP stores, whether the player opted out of the sale or sharing of their data or of targeted advertising under a US privacy law.<br/>
    /// Only the bits for that are decoded.
    /// </summary>
    internal static class GppUSOptOut {
        private const string Base64Url = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
        private const int    OptedOut  = 1;

        // Section id -> bit offsets of SaleOptOut, SharingOptOut and TargetedAdvertisingOptOut in the core segment,
        // read off the IAB's own encoder (@iabgpp/cmpapi 3.2.0); -1 where a section has no such field.
        private static readonly Dictionary<int, int[]> optOutBits = new() {
            { 7, new[] { 18, 20, 22 } } // usnat
          , { 8, new[] { 12, 14, -1 } } // usca
          , { 9, new[] { 12, -1, 14 } } // usva
          , { 10, new[] { 12, -1, 14 } } // usco
          , { 11, new[] { 14, -1, 16 } } // usut
          , { 12, new[] { 12, -1, 14 } } // usct
          , { 13, new[] { 12, -1, 14 } } // usfl
          , { 14, new[] { 12, -1, 14 } } // usmt
          , { 15, new[] { 12, -1, 14 } } // usor
          , { 16, new[] { 12, -1, 14 } } // ustx
          , { 17, new[] { 12, -1, 14 } } // usde
          , { 18, new[] { 14, -1, 16 } } // usia
          , { 19, new[] { 12, -1, 14 } } // usne
          , { 20, new[] { 12, -1, 14 } } // usnh
          , { 21, new[] { 12, -1, 14 } } // usnj
          , { 22, new[] { 12, -1, 14 } } // ustn
          , { 23, new[] { 12, -1, 14 } } // usmn
          , { 24, new[] { 16, -1, 18 } } // usmd
          , { 25, new[] { 16, -1, 18 } } // usin
          , { 26, new[] { 16, -1, 18 } } // usky
          , { 27, new[] { 16, -1, 18 } } // usri
        };

        /// <param name="gppString">IABGPP_HDR_GppString.</param>
        /// <param name="applicableSectionIds">IABGPP_GppSID: the ids in force, joined by '_'; empty to read every section.</param>
        public static bool Read(string gppString, string applicableSectionIds) {
            if (string.IsNullOrEmpty(gppString)) return false;

            var parts = gppString.Split('~');
            var ids   = HeaderSectionIds(parts[0], parts.Length - 1);
            var only  = ParseIds(applicableSectionIds);

            if (parts.Length != ids.Count + 1) throw new FormatException($"GPP: header declares {ids.Count} sections, found {parts.Length - 1} payloads");

            var optedOut = false;
            for (var i = 0; i < ids.Count; i++) {
                var section = ids[i];
                var core = Bits(parts[i + 1].Split('.')[0]);
                if (core.Length is 0) throw new FormatException($"GPP: section {section} has no core payload");
                if (!optOutBits.TryGetValue(section, out var offsets)) continue;

                // Validate every relevant field before honoring the applicable-section filter.
                foreach (var offset in offsets) {
                    if (offset < 0) continue;
                    var value = Int(core, offset, 2, $"section {section} opt-out");
                    if ((only.Count is 0 || only.Contains(section)) && value is OptedOut) optedOut = true;
                }
            }

            return optedOut;

            // Header core segment: type (6 bits), version (6), then the section ids as a Fibonacci-coded range.
            static List<int> HeaderSectionIds(string header, int payloadCount) {
                var bits  = Bits(header.Split('.')[0]);
                var ids   = new List<int>();
                var count = Int(bits, 12, 12, "header section count");
                if (Int(bits, 0, 6, "header type") is not 3 || Int(bits, 6, 6, "header version") is not 1) throw new FormatException("GPP: unsupported header type or version");
                var at    = 24;
                var last  = 0;
                for (var entry = 0; entry < count; entry++) {
                    var isRange = Int(bits, at++, 1, $"header entry {entry}") is 1;
                    var delta   = Fibonacci(bits, ref at);
                    if (delta > int.MaxValue - last) throw new FormatException($"GPP: section id overflows at entry {entry}");
                    var start   = last + delta;
                    last = start;
                    if (!isRange) {
                        if (ids.Count >= payloadCount) throw new FormatException($"GPP: missing payload for section {start}");
                        ids.Add(start);
                        continue;
                    }

                    var length = Fibonacci(bits, ref at);
                    if (length > int.MaxValue - last) throw new FormatException($"GPP: section range overflows at entry {entry}");
                    var end = last + length;
                    if ((long) ids.Count + end - start + 1 > payloadCount) throw new FormatException($"GPP: missing payloads for section range {start}-{end}");
                    last = end;
                    for (var id = start; ; id++) {
                        ids.Add(id);
                        if (id == end) break;
                    }
                }

                return ids;

                // Fibonacci coding: bit j adds the j-th of 1, 2, 3, 5, 8…; no two value bits are adjacent, so the first "11"
                // ends the code and its second 1 only terminates.
                static int Fibonacci(string bits, ref int at) {
                    long value = 0, previous = 0, current = 0;
                    var start = at;
                    while (at < bits.Length) {
                        var bit = bits[at++];
                        if (bit is '1' && at - start > 1 && bits[at - 2] is '1') return (int) value;

                        var fibonacci = at - start is 1 ? 1 : at - start is 2 ? 2 : previous + current;
                        if (fibonacci > int.MaxValue) throw new FormatException($"GPP: Fibonacci integer overflows at bit {start}");
                        previous = current;
                        current = fibonacci;
                        if (bit is '1') value += fibonacci;
                        if (value > int.MaxValue) throw new FormatException($"GPP: Fibonacci integer overflows at bit {start}");
                    }

                    throw new FormatException($"GPP: unterminated Fibonacci integer at bit {start}");
                }
            }

            static HashSet<int> ParseIds(string ids) {
                var set = new HashSet<int>();
                if (string.IsNullOrEmpty(ids)) return set;

                foreach (var id in ids.Split('_')) {
                    if (int.TryParse(id, out var value)) set.Add(value);
                }

                return set;
            }
        }

        private static string Bits(string base64Url) {
            var bits = new char[base64Url.Length * 6];
            for (var i = 0; i < base64Url.Length; i++) {
                var value = Base64Url.IndexOf(base64Url[i]);
                if (value < 0) throw new FormatException($"GPP: '{base64Url[i]}' is not base64url");

                for (var b = 0; b < 6; b++) bits[i * 6 + b] = (value >> (5 - b) & 1) == 1 ? '1' : '0';
            }

            return new string(bits);
        }

        private static int Int(string bits, int start, int length, string context) {
            if (start < 0 || length < 0 || start > bits.Length - length) throw new FormatException($"GPP: truncated {context} at bit {start}, need {length}, have {bits.Length}");
            var value = 0;
            for (var i = start; i < start + length; i++) value = value << 1 | (bits[i] == '1' ? 1 : 0);
            return value;
        }
    }
}