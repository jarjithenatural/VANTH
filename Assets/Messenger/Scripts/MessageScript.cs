using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Vanth.Messaging
{
    /// <summary>
    /// A talk on the messaging device, read from a plain text file (Assets/Messenger/Dialogue). The rules stand at the top of that file.
    /// The words live only there: nothing in the code knows them.
    /// </summary>
    public class MessageScript
    {
        public enum Kind { In, Ask, Wait, Signal }
        public struct Step { public Kind kind; public string text; public string[] answers; public float seconds; }

        public readonly List<Step> steps = new List<Step>();

        public static MessageScript Read(string source)
        {
            var m = new MessageScript(); int n = 0;
            foreach (var raw in source.Split('\n'))
            {
                n++; var l = raw.Trim(); if (l.Length == 0 || l[0] == '#') continue; string rest = l.Length > 1 ? l.Substring(1).Trim() : "";
                if (l[0] == '<') m.steps.Add(new Step { kind = Kind.In, text = rest });
                else if (l[0] == '>')
                {
                    var a = rest.Split('|'); for (int i = 0; i < a.Length; i++) a[i] = a[i].Trim(); if (a.Length != 3) throw new FormatException($"line {n}: a message needs exactly three answers, here are {a.Length}");
                    m.steps.Add(new Step { kind = Kind.Ask, answers = a });
                }
                else if (l.StartsWith("wait ")) m.steps.Add(new Step { kind = Kind.Wait, seconds = float.Parse(l.Substring(5), CultureInfo.InvariantCulture) });
                else if (l.StartsWith("signal ")) m.steps.Add(new Step { kind = Kind.Signal, text = l.Substring(7).Trim() });
                else throw new FormatException($"line {n} is none of '<', '>', 'wait', 'signal': {l}");
            }
            return m;
        }
    }
}
