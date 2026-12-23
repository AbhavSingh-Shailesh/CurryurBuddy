// The quiz. Networking questions are made right here, so the answers are always worked out, never guessed by an AI.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Curry {
class Q {
    public string Id = "", Ask = "", Why = "";
    public string[] A;
    public int Right;
}
class Study {
    readonly Random rnd;
    public Study(Random r) { rnd = r; }
    static string Ip(uint a) { return (a >> 24) + "." + ((a >> 16) & 255) + "." + ((a >> 8) & 255) + "." + (a & 255); }
    static uint Mask(int p) { return p == 0 ? 0 : 0xffffffffu << (32 - p); }
    // Puts the right answer among wrong ones, in a random order.
    Q Make(string id, string ask, string why, string right, params string[] wrong) {
        List<string> l = new List<string>();
        foreach (string w in wrong)
            if (w != right && !l.Contains(w) && l.Count < 3)
                l.Add(w);
        Q q = new Q { Id = id, Ask = ask, Why = why };
        int at = rnd.Next(l.Count + 1);
        for (int i = l.Count - 1; i > 0; i--) {
            int j = rnd.Next(i + 1);
            string t = l[i];
            l[i] = l[j];
            l[j] = t;
        }
        l.Insert(at, right);
        q.A = l.ToArray();
        q.Right = at;
        return q;
    }
    string[] Mix(params string[] a) {
        for (int i = a.Length - 1; i > 0; i--) {
            int j = rnd.Next(i + 1);
            string t = a[i];
            a[i] = a[j];
            a[j] = t;
        }
        return a;
    }
    uint Addr() {
        int k = rnd.Next(3);
        return k == 0   ? 0x0a000000u | (uint)rnd.Next(1 << 24)
               : k == 1 ? 0xac100000u | (uint)rnd.Next(1 << 20)
                        : 0xc0a80000u | (uint)rnd.Next(1 << 16);
    }
    public static readonly string[] SubKinds = { "sub.hosts", "sub.mask",  "sub.prefix", "sub.net",  "sub.bcast",   "sub.first",
                                                 "sub.last",  "sub.count", "sub.fit",    "sub.same", "sub.private", "sub.wild" };
    public Q Subnet(string kind) {
        int p = rnd.Next(17, 31);
        uint a = Addr(), m = Mask(p), net = a & m, bc = net | ~m;
        uint size = bc - net + 1;
        if (a == net || a == bc)
            a = net + 1 + (uint)rnd.Next((int)Math.Min(size - 2, 1000));
        string at = Ip(a) + "/" + p, blk = "A /" + p + " has " + size + " addresses, from " + Ip(net) + " to " + Ip(bc) + ".";
        switch (kind) {
        case "sub.hosts":
            return Make(kind, "How many usable host addresses are in a /" + p + "?",
                        "32 - " + p + " = " + (32 - p) + " host bits. 2^" + (32 - p) + " - 2 = " + (size - 2) +
                            ". The two you lose are the network and broadcast addresses.",
                        (size - 2).ToString(),
                        Mix(size.ToString(), (size / 2 - 2 > 0 ? size / 2 - 2 : size + 2).ToString(), (size * 2 - 2).ToString(),
                            (size - 1).ToString()));
        case "sub.mask":
            return Make(kind, "What is the subnet mask for /" + p + "?",
                        "/" + p + " means the first " + p + " bits are ones, which gives " + Ip(m) + ".", Ip(m),
                        Mix(Ip(Mask(p - 1)), Ip(Mask(p + 1)), Ip(Mask(p - 2)), Ip(~m)));
        case "sub.prefix":
            return Make(kind, "Which prefix length matches the mask " + Ip(m) + "?",
                        Ip(m) + " has " + p + " ones in a row, so it is /" + p + ".", "/" + p,
                        Mix("/" + (p - 1), "/" + (p + 1), "/" + (p > 24 ? p - 2 : p + 2), "/" + (p - 3)));
        case "sub.net": {
            uint w1 = a & Mask(p - 1), w2 = net + size, w3 = a & Mask(24), w4 = net + 1;
            return Make(kind, "What is the network address of " + at + "?", blk + " The first one is the network address.",
                        Ip(net), Mix(Ip(w1), Ip(w2), Ip(w3), Ip(w4), Ip(net - size)));
        }
        case "sub.bcast":
            return Make(kind, "What is the broadcast address for " + at + "?", blk + " The last one is the broadcast address.",
                        Ip(bc), Mix(Ip(bc - 1), Ip(bc + size), Ip(net | ~Mask(24)), Ip(bc + 1), Ip(net)));
        case "sub.first":
            return Make(kind, "What is the first usable host address in the subnet that contains " + at + "?",
                        blk + " The first usable host is one after the network address.", Ip(net + 1),
                        Mix(Ip(net), Ip(net + 2), Ip(bc - 1), Ip(net + size + 1)));
        case "sub.last":
            return Make(kind, "What is the last usable host address in the subnet that contains " + at + "?",
                        blk + " The last usable host is one before the broadcast address.", Ip(bc - 1),
                        Mix(Ip(bc), Ip(bc - 2), Ip(net + 1), Ip(bc + size - 1)));
        case "sub.count": {
            int b = rnd.Next(1, 7), from = rnd.Next(2) == 0 ? 24 : 16;
            return Make(kind, "You split a /" + from + " into /" + (from + b) + " subnets. How many do you get?",
                        "You borrowed " + b + (b == 1 ? " bit" : " bits") + ", and 2^" + b + " = " + (1 << b) + ".",
                        (1 << b).ToString(),
                        Mix((1 << b + 1).ToString(), ((1 << b) - 2 > 0 ? (1 << b) - 2 : 6).ToString(),
                            (b * 2 == 1 << b ? 3 : b * 2).ToString(), (1 << b + 2).ToString()));
        }
        case "sub.fit": {
            int need = rnd.Next(5, 500), h = 2;
            while ((1 << h) - 2 < need)
                h++;
            int r = 32 - h;
            return Make(kind, "You need room for " + need + " hosts. What is the smallest subnet that fits them?",
                        "2^" + h + " - 2 = " + ((1 << h) - 2) + " usable hosts, and " +
                            (h > 2 ? "2^" + (h - 1) + " - 2 = " + ((1 << h - 1) - 2) + " would be too small"
                                   : "anything smaller is too small") +
                            ". So /" + r + ".",
                        "/" + r, Mix("/" + (r + 1), "/" + (r - 1), "/" + (r + 2), "/" + (r - 2)));
        }
        case "sub.same": {
            p = rnd.Next(25, 29);
            m = Mask(p);
            net = (0xc0a80100u | (uint)rnd.Next(256)) & m;
            size = ~m + 1;
            uint h = net + 1 + (uint)rnd.Next((int)size - 2), ok;
            do
                ok = net + 1 + (uint)rnd.Next((int)size - 2);
            while (ok == h);
            uint o1 = 0xc0a80100u | ((net + size + 3) & 255), o2 = 0xc0a80100u | ((net - size + 5) & 255),
                 o3 = 0xc0a80200u | (ok & 255);
            return Make(kind, "Which address is in the same subnet as " + Ip(h) + "/" + p + "?",
                        "That subnet runs from " + Ip(net) + " to " + Ip(net + size - 1) + ".", Ip(ok),
                        Mix(Ip(o1), Ip(o2), Ip(o3)));
        }
        case "sub.wild":
            return Make(kind, "What is the wildcard mask for /" + p + "?",
                        "A wildcard mask is the subnet mask flipped: 255.255.255.255 minus " + Ip(m) + " is " + Ip(~m) + ".",
                        Ip(~m), Mix(Ip(m), Ip(~Mask(p + 1)), Ip(~Mask(p - 1)), Ip(~Mask(p - 2))));
        default: {
            string[] pr = { "10.200.4.9", "172.16.0.5", "172.31.255.1", "192.168.50.2", "10.0.0.1", "172.20.10.3" },
                     pu = { "172.32.0.1", "192.169.1.1", "11.0.0.7", "8.8.8.8", "172.15.9.9", "193.168.0.1", "100.1.2.3" };
            return Make("sub.private", "Which of these is a private address?",
                        "Private ranges are 10.0.0.0/8, 172.16.0.0/12 (172.16 to 172.31) and 192.168.0.0/16.",
                        pr[rnd.Next(pr.Length)], Mix(pu));
        }
        }
    }
    // question | right answer | wrong | wrong | wrong | why
    static readonly string[] Ports = {
        "Which port does HTTPS use?|443|80|8443|22|HTTPS is HTTP inside TLS, on TCP 443. Plain HTTP uses 80.",
        "Which port does SSH use?|22|23|21|3389|SSH is TCP 22. Telnet, its unencrypted ancestor, is 23.",
        "Which port does DNS use?|53|67|25|110|DNS uses port 53: UDP for most lookups, TCP for big answers and zone transfers.",
        "Which service runs on TCP port 23?|Telnet|SSH|FTP|SMTP|Telnet is 23 and sends everything as plain text, so use SSH " +
            "instead.",
        "Which port does Remote Desktop (RDP) use?|3389|5900|22|1433|RDP listens on 3389.",
        "Which UDP port does a DHCP server listen on?|67|68|69|53|The server listens on 67 and the client on 68.",
        "Which UDP port does a DHCP client use?|68|67|69|161|The client uses 68 and the server 67.",
        "Which port does TFTP use?|UDP 69|TCP 21|UDP 53|TCP 69|TFTP is a tiny file transfer over UDP 69, with no login.",
        "Which port does FTP use for control commands?|TCP 21|TCP 20|TCP 22|UDP 69|Commands go over 21. In active mode the " +
            "data goes over 20.",
        "Which port does SMTP use between mail servers?|25|110|143|443|Mail servers talk to each other on TCP 25.",
        "Which UDP port does SNMP use for queries?|161|162|514|123|Queries go to 161, and traps are sent to 162.",
        "Which port does NTP use?|UDP 123|UDP 161|TCP 123|UDP 514|NTP keeps clocks in sync over UDP 123.",
        "Which port does syslog normally use?|UDP 514|UDP 123|TCP 443|UDP 161|Classic syslog is UDP 514.",
        "Which port does LDAP use?|389|636|88|445|LDAP is 389. The encrypted version, LDAPS, is 636.",
        "Which port does SMB file sharing use?|445|443|139|3306|Modern SMB runs straight over TCP 445."
    };
    static readonly string[] Layers = {
        "At which OSI layer does a router make its decisions?|Layer 3, Network|Layer 2, Data link|Layer 4, Transport|Layer 1, " +
            "Physical|Routers forward by IP address, which is layer 3.",
        "Which address does a basic switch use to forward frames?|MAC address|IP address|Port number|Hostname|A layer 2 switch " +
            "looks at destination MAC addresses.",
        "What is the unit of data at layer 2 called?|Frame|Packet|Segment|Bit|Frames at layer 2, packets at layer 3, segments " +
            "at layer 4.",
        "What is the unit of data at layer 3 called?|Packet|Frame|Segment|Bit|Layer 3 carries packets.",
        "Which layer do TCP and UDP belong to?|Transport|Network|Session|Data link|TCP and UDP are layer 4, Transport.",
        "What does ARP do?|Finds the MAC address for a known IPv4 address|Finds the IP address for a name|Gives out IP " +
            "addresses|Finds the best route|ARP asks the local network \"who has this IP?\" and gets a MAC back.",
        "What is the correct order of the TCP handshake?|SYN, SYN-ACK, ACK|SYN, ACK, SYN-ACK|ACK, SYN, SYN-ACK|SYN, ACK, " +
            "FIN|Client says SYN, server answers SYN-ACK, client finishes with ACK.",
        "Which one is true about UDP?|It sends without checking that data arrived|It guarantees delivery|It uses a three-way " +
            "handshake|It puts data back in order|UDP has no handshake and no retransmission, which makes it light and fast.",
        "What is the destination MAC address of a broadcast frame?|FF:FF:FF:FF:FF:FF|00:00:00:00:00:00|01:00:5E:00:00:01|The " +
            "router's MAC|All ones means every device on the LAN takes it.",
        "How long is a MAC address?|48 bits|32 bits|64 bits|128 bits|48 bits, written as 12 hex digits. The first half names " +
            "the maker.",
        "How long is an IPv6 address?|128 bits|64 bits|32 bits|256 bits|IPv6 is 128 bits, IPv4 is 32.",
        "What is ::1 in IPv6?|Loopback|Default route|A link-local address|A multicast address|::1 is IPv6's version of " +
            "127.0.0.1.",
        "Which IPv6 prefix is link-local?|FE80::/10|2000::/3|FC00::/7|FF00::/8|Every IPv6 interface makes itself an FE80 " +
            "address.",
        "What is the order of messages when a PC gets an address by DHCP?|Discover, Offer, Request, Acknowledge|Request, " +
            "Offer, Discover, Acknowledge|Discover, Request, Offer, Acknowledge|Offer, Discover, Request, Acknowledge|Remember " +
            "DORA.",
        "A PC gives itself 169.254.10.7. What most likely happened?|It could not reach a DHCP server|The DNS server is " +
            "down|The cable is too fast|It has a static address|169.254.0.0/16 is APIPA, what a PC uses when DHCP does not " +
            "answer.",
        "Which command shows the path packets take, hop by hop, on Windows?|tracert|ping|ipconfig|netstat|tracert raises the " +
            "TTL one step at a time, so each router reveals itself."
    };
    static readonly string[] Cisco = {
        "What does a VLAN do?|Splits one switch into separate broadcast domains|Joins two routers together|Encrypts traffic " +
            "between switches|Gives out IP addresses|Each VLAN is its own broadcast domain, so talking between them needs " +
            "routing.",
        "Which standard tags frames on a trunk link?|802.1Q|802.11|802.3af|802.1X|802.1Q adds a 4-byte tag with the VLAN number.",
        "What problem does Spanning Tree Protocol prevent?|Switching loops|IP address conflicts|Slow DNS|Weak Wi-Fi|STP blocks " +
            "spare links so broadcasts can't circle forever.",
        "Which switch becomes the STP root bridge?|The one with the lowest bridge ID|The one with the highest MAC address|The " +
            "newest one|The one with the most ports|Lowest priority wins, then lowest MAC address.",
        "What is the default administrative distance of OSPF?|110|90|120|1|Static is 1, EIGRP 90, OSPF 110, RIP 120.",
        "What is the administrative distance of a static route by default?|1|0|5|110|Connected routes are 0, static routes 1.",
        "What does OSPF use as its metric?|Cost, based on bandwidth|Hop count|Delay only|Packet loss|OSPF adds up the cost of " +
            "each link, and faster links cost less.",
        "Two routes match a packet: 10.0.0.0/8 and 10.1.0.0/16. The packet goes to 10.1.5.5. Which one is " +
            "used?|10.1.0.0/16|10.0.0.0/8|Both, in turns|Neither, it is dropped|The longest prefix match always wins.",
        "Which command shows a short list of interfaces with their IPs and status?|show ip interface brief|show " +
            "running-config|show vlan brief|show ip route|It is the first command most people type on a router.",
        "Which mode do you need to be in to type hostname R1?|Global configuration mode|User EXEC mode|Interface configuration " +
            "mode|ROM monitor|enable, then configure terminal.",
        "Which command saves the running configuration?|copy running-config startup-config|write erase|reload|copy " +
            "startup-config running-config|Without it, your changes vanish on reboot.",
        "What does PAT, or NAT overload, do?|Lets many devices share one public IP by using ports|Gives every device its own " +
            "public IP|Translates names to addresses|Blocks unused ports|Each connection gets its own source port, so replies " +
            "find " +
            "their way back.",
        "Where should a standard ACL usually go?|Close to the destination|Close to the source|On every router|Only on " +
            "switches|It filters by source only, so placing it early would block too much.",
        "What is at the end of every Cisco ACL?|An implicit deny|An implicit permit|A log entry|A reload|Anything not " +
            "permitted gets dropped.",
        "Which protocol lets two routers share one virtual gateway IP?|HSRP|DHCP|STP|CDP|HSRP keeps a standby router ready, so " +
            "the gateway survives a failure.",
        "What does EtherChannel do?|Bundles several links into one logical link|Splits one link into many|Encrypts a " +
            "trunk|Finds loops|More bandwidth, and STP sees a single link.",
        "What does port security on a switch limit?|Which or how many MAC addresses can use a port|Which websites open|The " +
            "speed of a port|The number of VLANs|By default a violation shuts the port down."
    };
    static readonly string[] Safe = {
        "What does the principle of least privilege mean?|Give only the access someone needs|Give everyone the same " +
            "access|Never give admin rights|Change passwords weekly|If an account is stolen, less can go wrong.",
        "What do the letters in the CIA triad stand for?|Confidentiality, Integrity, Availability|Control, Identity, " +
            "Access|Confidentiality, Identity, Authentication|Cipher, Integrity, Access|Keep it secret, keep it correct, keep " +
            "it " +
            "reachable.",
        "What makes asymmetric encryption different?|It uses a public key and a private key|It uses no key|It is always " +
            "faster|It can't be used online|What one key locks, only the other unlocks.",
        "Which one is a one-way function?|Hashing|Encryption|Encoding|Compression|You can check a hash, but not turn it back " +
            "into the original.",
        "Why are passwords salted before hashing?|So equal passwords get different hashes|To make them shorter|To encrypt them " +
            "twice|So admins can read them|Salt also ruins precomputed rainbow tables.",
        "What does an IPS do that an IDS does not?|Blocks traffic, not just reports it|Encrypts traffic|Logs events|Scans " +
            "email only|IDS detects, IPS prevents.",
        "What is an attacker doing in ARP spoofing?|Pretending to be another device on the LAN|Guessing passwords|Flooding a " +
            "website|Reading the DNS cache|Fake ARP replies pull traffic through the attacker's machine.",
        "Which Wi-Fi security is the strongest here?|WPA3|WPA2|WPA|WEP|WEP can be broken in minutes. WPA3 also protects " +
            "against offline guessing.",
        "Two logins ask for a password and a PIN. Is that multi-factor?|No, both are things you know|Yes, there are two " +
            "secrets|Yes, if the PIN is long|Only on Wi-Fi|You need different kinds: something you know, have or are.",
        "What is a DMZ in a network?|A zone for public servers, kept apart from the inside|A backup data center|An encrypted " +
            "tunnel|A Wi-Fi dead spot|If a public server is hacked, the inside is still behind a firewall."
    };
    Q Bank(string pre, string[] b, int i) {
        string[] p = b[i].Split('|');
        return Make(pre + i, p[0], p[5], p[1], p[2], p[3], p[4]);
    }
    Q ById(string id) {
        string[] p = id.Split('.');
        if (p.Length != 2)
            return null;
        if (p[0] == "sub")
            return Subnet(id);
        string[] b = p[0] == "port" ? Ports : p[0] == "osi" ? Layers : p[0] == "cisco" ? Cisco : p[0] == "sec" ? Safe : null;
        int i;
        return b != null && int.TryParse(p[1], out i) && i >= 0 && i < b.Length ? Bank(p[0] + ".", b, i) : null;
    }
    public static string Topic(string s) {
        s = " " + s.ToLowerInvariant() + " ";
        if (s.Contains("subnet") || s.Contains("ip address"))
            return "sub";
        if (s.Contains(" port"))
            return "port";
        if (s.Contains("osi") || s.Contains("layer"))
            return "osi";
        if (s.Contains("cisco") || s.Contains("switch") || s.Contains("rout") || s.Contains("vlan"))
            return "cisco";
        if (s.Contains("security") || s.Contains("cyber"))
            return "sec";
        if (s.Trim() == "" || s.Contains("network") || s.Contains("ccna") || s.Contains("anything") || s.Contains("my class"))
            return "mix";
        return "";
    }
    public static string Name(string t) {
        return t == "sub"     ? "subnetting"
               : t == "port"  ? "ports"
               : t == "osi"   ? "layers and protocols"
               : t == "cisco" ? "switching and routing"
               : t == "sec"   ? "security"
               : t == "mix"   ? "networking"
                              : t;
    }
    public static string IdName(string id) {
        string k = id.Split('.')[0];
        if (k != "sub")
            return Name(k);
        switch (id) {
        case "sub.hosts":
            return "counting hosts";
        case "sub.mask":
        case "sub.prefix":
            return "masks and prefixes";
        case "sub.net":
            return "network addresses";
        case "sub.bcast":
            return "broadcast addresses";
        case "sub.first":
        case "sub.last":
            return "usable host ranges";
        case "sub.count":
            return "splitting networks";
        case "sub.fit":
            return "picking a subnet size";
        case "sub.wild":
            return "wildcard masks";
        case "sub.private":
            return "private addresses";
        }
        return "subnetting";
    }
    // Things you missed before come back first.
    public List<Q> Round(string topic, int n, Dictionary<string, int> missed) {
        List<string> ids = new List<string>();
        foreach (string k in topic == "mix" ? new string[] { "sub", "sub2", "port", "osi", "cisco", "sec" }
                                            : new string[] { topic }) {
            if (k == "sub" || k == "sub2") {
                if (k == "sub")
                    ids.AddRange(SubKinds);
                continue;
            }
            int c = (k == "port" ? Ports : k == "osi" ? Layers : k == "cisco" ? Cisco : Safe).Length;
            for (int i = 0; i < c; i++)
                ids.Add(k + "." + i);
        }
        List<string> pick = new List<string>();
        List<KeyValuePair<string, int>> old = new List<KeyValuePair<string, int>>();
        foreach (KeyValuePair<string, int> m in missed)
            if (m.Value > 0 && ids.Contains(m.Key))
                old.Add(m);
        old.Sort(delegate(KeyValuePair<string, int> a, KeyValuePair<string, int> b) { return b.Value - a.Value; });
        foreach (KeyValuePair<string, int> m in old)
            if (pick.Count < (n + 1) / 2)
                pick.Add(m.Key);
        for (int guard = 0; pick.Count < n && guard < 400; guard++) {
            string id = topic == "mix" && rnd.Next(3) == 0 ? SubKinds[rnd.Next(SubKinds.Length)] : ids[rnd.Next(ids.Count)];
            if (!pick.Contains(id) || guard > 200)
                pick.Add(id);
        }
        for (int i = pick.Count - 1; i > 0; i--) {
            int j = rnd.Next(i + 1);
            string t = pick[i];
            pick[i] = pick[j];
            pick[j] = t;
        }
        List<Q> r = new List<Q>();
        foreach (string id in pick) {
            Q q = ById(id);
            if (q != null && q.A.Length > 1)
                r.Add(q);
        }
        return r;
    }
}

// The little window with buttons, for the quiz and for rock paper scissors.
class CardBox : Form {
    readonly Label ask = new Label(), foot = new Label();
    readonly Button[] b = new Button[4];
    readonly Button next = new Button(), x = new Button();
    readonly float k;
    public Action<int> Pick;
    public Action Next, Closed2;
    bool open;
    int cnt;
    static readonly Color Dark = Color.FromArgb(10, 36, 23), Pale = Color.FromArgb(222, 252, 238),
                          Green = Color.FromArgb(43, 245, 143), Mid = Color.FromArgb(143, 207, 176);
    public CardBox(float dpi) {
        k = dpi;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Dark;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None;
        ask.ForeColor = Pale;
        ask.Font = new Font("Segoe UI", 11f);
        foot.ForeColor = Mid;
        foot.Font = new Font("Segoe UI", 9f);
        Controls.Add(ask);
        Controls.Add(foot);
        for (int i = 0; i < 4; i++) {
            int n = i;
            b[i] = Btn();
            b[i].TextAlign = ContentAlignment.MiddleLeft;
            b[i].Click += delegate {
                Choose(n);
            };
        }
        Btn(next);
        next.Text = "Next";
        next.Click += delegate {
            if (Next != null)
                Next();
        };
        Btn(x);
        x.Text = "\u00d7";
        x.AccessibleName = "Close";
        x.FlatAppearance.BorderSize = 0;
        x.Click += delegate {
            Done();
            if (Closed2 != null)
                Closed2();
        };
        KeyDown += delegate(object o, KeyEventArgs e) {
            int i = e.KeyCode >= Keys.A && e.KeyCode <= Keys.D     ? e.KeyCode - Keys.A
                    : e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D4 ? e.KeyCode - Keys.D1
                                                                   : -1;
            if (i >= 0 && i < cnt && open) {
                e.Handled = true;
                Choose(i);
            } else if (e.KeyCode == Keys.Escape) {
                e.Handled = true;
                Done();
                if (Closed2 != null)
                    Closed2();
            }
        };
    }
    Button Btn() {
        Button q = new Button();
        Btn(q);
        return q;
    }
    void Btn(Button q) {
        q.FlatStyle = FlatStyle.Flat;
        q.BackColor = Dark;
        q.ForeColor = Pale;
        q.Font = new Font("Segoe UI", 10f);
        q.FlatAppearance.BorderColor = Color.FromArgb(31, 110, 70);
        q.FlatAppearance.MouseOverBackColor = Color.FromArgb(18, 62, 40);
        q.UseMnemonic = false;
        Controls.Add(q);
    }
    void Choose(int i) {
        if (!open)
            return;
        open = false;
        if (Pick != null)
            Pick(i);
    }
    protected override CreateParams CreateParams {
        get {
            CreateParams c = base.CreateParams;
            c.ExStyle |= 0x80;
            return c;
        }
    }
    protected override void OnPaint(PaintEventArgs e) {
        using (Pen p = new Pen(Green, 2)) e.Graphics.DrawRectangle(p, 1, 1, Width - 2, Height - 2);
    }
    int P(double v) { return (int)Math.Round(v * k); }
    void Lay(int buttons, bool nx) {
        int w = P(400), y = P(14), inner = w - P(32);
        Size s = TextRenderer.MeasureText(ask.Text, ask.Font, new Size(inner - P(24), 2000), TextFormatFlags.WordBreak);
        ask.SetBounds(P(16), y, inner - P(20), s.Height + P(4));
        y += s.Height + P(12);
        for (int i = 0; i < 4; i++) {
            b[i].Visible = i < buttons;
            if (i >= buttons)
                continue;
            Size t = TextRenderer.MeasureText(b[i].Text, b[i].Font, new Size(inner - P(20), 2000), TextFormatFlags.WordBreak);
            int h = Math.Max(P(32), t.Height + P(12));
            b[i].SetBounds(P(16), y, inner, h);
            y += h + P(6);
        }
        Size f =
            TextRenderer.MeasureText(foot.Text, foot.Font, new Size(inner - (nx ? P(96) : 0), 2000), TextFormatFlags.WordBreak);
        int fh = Math.Max(f.Height + P(4), nx ? P(32) : 0);
        foot.SetBounds(P(16), y + P(4), inner - (nx ? P(96) : 0), fh);
        next.Visible = nx;
        next.SetBounds(w - P(16 + 84), y + P(4), P(84), P(32));
        y += fh + P(14);
        x.SetBounds(w - P(34), P(6), P(28), P(28));
        x.BringToFront();
        Size = new Size(w, y);
        Invalidate();
    }
    public void Ask(string q, string[] a, string f, bool letters) {
        cnt = Math.Min(4, a.Length);
        SuspendLayout();
        ask.Text = q;
        for (int i = 0; i < 4; i++) {
            b[i].Text = i < a.Length ? (letters ? "ABCD"[i] + ".  " : "") + a[i] : "";
            b[i].BackColor = Dark;
            b[i].ForeColor = Pale;
        }
        foot.Text = f;
        Lay(Math.Min(4, a.Length), false);
        ResumeLayout();
        open = true;
    }
    public void Answer(int right, int chose, string why, string nx) {
        if (right >= 0) {
            b[right].BackColor = Color.FromArgb(24, 120, 72);
            if (chose != right && chose >= 0) {
                b[chose].BackColor = Color.FromArgb(110, 44, 34);
            }
        }
        foot.Text = why;
        next.Text = nx;
        Lay(cnt, true);
        if (Visible)
            next.Focus();
    }
    public void Put(int px, int py, Rectangle area) {
        Location = new Point(Math.Max(area.Left + 4, Math.Min(area.Right - Width - 4, px)),
                             Math.Max(area.Top + 4, Math.Min(area.Bottom - Height - 4, py)));
    }
    public void Done() {
        open = false;
        Hide();
    }
}
}
