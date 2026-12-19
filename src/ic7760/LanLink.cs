using System;

namespace HamRadioLink.IC7760
{
    // liaison réseau Icom (UDP, voir ..\IcomLan.cs) présentée comme les autres liaisons de la fenêtre IC-7760 : trames CI-V en octets
    public class LanLink : ILink
    {
        readonly HamRadioLink.IcomLanLink inner; readonly FrameParser parser = new FrameParser(); bool open;
        public event Action<byte[]> Frame;
        public LanLink(HamRadioLink.IcomLanLink l)
        {
            inner = l; parser.Frame += delegate(byte[] f) { Action<byte[]> h = Frame; if (h != null) h(f); };
            inner.Data += delegate(string s) { byte[] b = HamRadioLink.Civ.L1.GetBytes(s); parser.Feed(b, b.Length); };
        }
        public string Name { get { return inner.Name; } }
        public bool IsOpen { get { return open; } }
        public bool Open(out string err) { open = inner.Open(out err); return open; }
        public void Close() { open = false; inner.Close(); }
        public void Send(byte[] frame) { inner.Send(HamRadioLink.Civ.L1.GetString(frame, 0, frame.Length)); }
    }
}
