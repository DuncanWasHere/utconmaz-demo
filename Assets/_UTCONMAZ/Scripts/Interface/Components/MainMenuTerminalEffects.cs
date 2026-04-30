using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace Utconmaz.Interface {
    public class MainMenuTerminalEffects : MonoBehaviour {
        [Header("Buffer")] [SerializeField] private int maxVisibleLines = 11;
        [SerializeField] private float minLineDelay = 0.18f;
        [SerializeField] private float maxLineDelay = 0.85f;

        [Header("Bursts")] [SerializeField] private float burstChance = 0.18f;
        [SerializeField] private int minBurstLines = 2;
        [SerializeField] private int maxBurstLines = 5;

        [Header("Noise")] [SerializeField] private float minPacketNoiseDelay = 6f;
        [SerializeField] private float maxPacketNoiseDelay = 15f;

        private readonly List<string> buffer = new();

        private readonly string[] facilities = {
            "Los Alamos National Laboratory",
            "Sandia National Laboratories",
            "Kirtland AFB",
            "White Sands Missile Range",
            "Fort Huachuca",
            "Dugway Proving Ground",
            "Tooele Army Depot",
            "Hill Air Force Base",
            "Camp Navajo",
            "Holloman AFB",
            "Cannon AFB",
            "Cheyenne Mountain Complex",
            "China Lake",
            "Navajo Generating Station",
            "Four Corners Power Plant",
            "Page Station",
            "Glen Canyon Dam",
            "Bureau of Reclamation regional net",
            "BLM district uplink",
            "USGS field telemetry"
        };

        private readonly string[] interfaces = {
            "eth0",
            "eth1",
            "mesh0",
            "rf0",
            "sat0",
            "lo",
            "br0",
            "wan0",
            "lan0"
        };

        private readonly string[] nodeNames = {
            "TEIVAH-04",
            "ARCHIVE-09",
            "MESA-12",
            "DUSTNET-03",
            "YARROW-07",
            "GILA-02",
            "JERICHO-11",
            "SUNDOG-05",
            "MALPAIS-08",
            "REDMESH-06",
            "BARSTOW-21",
            "SUNLINE-14",
            "CHACO-05",
            "KIVA-18",
            "ANANSI-02"
        };

        private readonly string[] promptStates = {
            "> MONITORING",
            "> ROUTING",
            "> LISTENING",
            "> AUTHENTICATING",
            "> HANDSHAKE",
            "> PING",
            "> RELAY",
            "> QUERY",
            "> SCANNING",
            "> NEGOTIATING LINK",
            "> ARP",
            "> LINK STATE",
            "> RESOLVING",
            "> MESH DISCOVERY",
            "> RADIO WATCH"
        };

        private readonly string[] services = {
            "sat-relay",
            "mesh-router",
            "archive-sync",
            "dns-cache",
            "uplink",
            "backbone",
            "handshake",
            "telemetry",
            "routing-daemon",
            "auth-gateway",
            "dhcpd",
            "arpwatch",
            "ntp-bridge",
            "packet-forwarder",
            "field-broker"
        };

        private readonly string[] vendors = {
            "MOTOROLA",
            "HUGHES",
            "RAYTHEON",
            "COLLINS",
            "WESTINGHOUSE",
            "UNISYS",
            "IBM",
            "SUN",
            "DEC",
            "LORAL"
        };

        private readonly string[] zones = {
            "four-corners",
            "albuquerque",
            "durango",
            "farmington",
            "gallup",
            "cortez",
            "moab",
            "page",
            "flagstaff",
            "kayenta",
            "shiprock",
            "blanding",
            "teec-nos-pos",
            "st-george",
            "lake-mead",
            "high-mesa",
            "dry-river",
            "south-grid",
            "north-grid",
            "teivah-station",
            "los-alamos",
            "sandia",
            "white-sands",
            "kirtland",
            "dugway",
            "tooele",
            "hill-afb",
            "cannon-afb",
            "holloman",
            "fort-huachuca",
            "naval-air-weapons-china-lake",
            "camp-navajo",
            "yucca-flat",
            "cheyenne-mtn"
        };

        private bool cursorVisible = true;

        private Label packetNoise;
        private Label systemStatus;
        private Label terminalLine;

        private void OnEnable() {
            var root = GetComponent<UIDocument>().rootVisualElement;

            terminalLine = root.Q<Label>("terminalLine");
            systemStatus = root.Q<Label>("systemStatus");
            packetNoise = root.Q<Label>("packetNoise");

            buffer.Clear();
            systemStatus.text = string.Empty;

            StopAllCoroutines();
            StartCoroutine(CursorBlink());
            StartCoroutine(StreamTerminal());
            StartCoroutine(PacketNoise());
        }

        private IEnumerator CursorBlink() {
            while (true) {
                cursorVisible = !cursorVisible;
                UpdatePrompt();
                yield return new WaitForSeconds(0.45f);
            }
        }

        private IEnumerator StreamTerminal() {
            AddLine("DERPANET/9 terminal session opened");
            AddLine("kernel: probing field interfaces...");
            AddLine("kernel: " + Pick(interfaces) + " link detected");
            AddLine("netmon: loading route cache...");
            AddLine("authd: verifying relay certificates...");
            AddLine("monitor attached: status-panel/tty0");
            AddLine("idle link state entered");

            while (true) {
                AddLine(GenerateMessage());

                if (Random.value < burstChance) {
                    var burstCount = Random.Range(minBurstLines, maxBurstLines + 1);

                    for (var i = 0; i < burstCount; i++) {
                        yield return new WaitForSeconds(Random.Range(0.05f, 0.16f));
                        AddLine(GenerateMessage());
                    }
                }

                yield return new WaitForSeconds(Random.Range(minLineDelay, maxLineDelay));
            }
        }

        private IEnumerator PacketNoise() {
            while (true) {
                yield return new WaitForSeconds(Random.Range(minPacketNoiseDelay, maxPacketNoiseDelay));

                packetNoise.text = Random.value < 0.5f
                    ? "[PACKET LOSS]"
                    : "[RETRANSMIT REQUEST]";

                packetNoise.style.opacity = 1f;

                if (Random.value < 0.75f) {
                    AddLine(
                        "warning: packet loss detected on " + Pick(nodeNames).ToLower() + " via " + Pick(interfaces));
                    AddLine("tcp: fast retransmit seq=" + Random.Range(100000, 999999));
                }

                yield return new WaitForSeconds(Random.Range(0.12f, 0.28f));

                packetNoise.style.opacity = 0f;
            }
        }

        private void UpdatePrompt() {
            var state = Pick(promptStates);
            terminalLine.text = cursorVisible ? state + "_" : state + " ";
        }

        private void AddLine(string line) {
            buffer.Add(FormatLine(line));

            while (buffer.Count > maxVisibleLines) {
                buffer.RemoveAt(0);
            }

            systemStatus.text = string.Join("\n", buffer);

            if (Random.value < 0.35f) {
                UpdatePrompt();
            }
        }

        private string FormatLine(string message) {
            return "[" + TimeStamp() + "] " + message;
        }

        private string TimeStamp() {
            return DateTime.Now.ToString("HH:mm:ss");
        }

        private string GenerateMessage() {
            var category = Random.Range(0, 22);

            switch (category) {
                case 0:
                    return "link established to " + Pick(nodeNames) + " (" + Pick(zones) + ")";
                case 1:
                    return "route metric updated: " + Pick(nodeNames) + " -> " + Pick(nodeNames) + " cost=" +
                           Random.Range(2, 32);
                case 2:
                    return "service heartbeat ok: " + Pick(services) + "@" + Pick(nodeNames).ToLower();
                case 3:
                    return "uplink jitter " + Random.Range(18, 240) + "ms via " + Pick(nodeNames);
                case 4:
                    return "mesh peer discovered: " + Pick(nodeNames) + " signal=" + Random.Range(-92, -48) + "dBm";
                case 5:
                    return "auth token refreshed for " + Pick(services) + " session=" + Random.Range(1000, 9999);
                case 6:
                    return "archive fragment requested from " + Pick(nodeNames) + " block " + Random.Range(12, 844);
                case 7:
                    return "dns cache stale; resolving host " + Pick(services) + "." + Pick(zones) + ".mesh";
                case 8:
                    return "telemetry burst received from " + Pick(nodeNames) + " temp=" + Random.Range(28, 71) + "C";
                case 9:
                    return "handshake retry " + Random.Range(1, 5) + " on channel " + Random.Range(2, 16);
                case 10:
                    return GenerateArpMessage();
                case 11:
                    return GenerateDhcpMessage();
                case 12:
                    return GenerateDnsMessage();
                case 13:
                    return GenerateInterfaceMessage();
                case 14:
                    return GenerateRouteMessage();
                case 15:
                    return GenerateHardwareMessage();
                case 16:
                    return GenerateFacilityMessage();
                case 17:
                    return GeneratePingMessage();
                case 18:
                    return GenerateTcpMessage();
                case 19:
                    return GenerateRadioMessage();
                case 20:
                    return GenerateRareMessage();
                default:
                    return GenerateAmbientMessage();
            }
        }

        private string GenerateAmbientMessage() {
            string[] messages = {
                "listening for relay beacons...",
                "polling dead drop directories...",
                "sweeping abandoned channels...",
                "monitoring low-band traffic...",
                "checking sat horizon lock...",
                "observing archive chatter...",
                "maintaining degraded uplink...",
                "sync drift corrected",
                "route cache compacted",
                "standby carrier detected",
                "watchdog tick ok",
                "carrier detect asserted on rf0",
                "polling field repeaters...",
                "ntp drift within threshold",
                "scanning dormant subnets..."
            };

            return Pick(messages);
        }

        private string GenerateRareMessage() {
            string[] rareMessages = {
                "warning: ghost route detected on trunk line",
                "carrier dropped; falling back to desert mesh",
                "obsolete cipher offered by remote peer",
                "mirror node responded with invalid epoch",
                "archive shard mismatch; requesting parity block",
                "sat-relay occluded by weather interference",
                "loopback noise exceeds threshold",
                "link accepted under degraded trust policy",
                "unknown beacon signature observed on channel 9",
                "handoff complete: backbone -> field relay",
                "radio horizon unstable; compensating phase drift",
                "passive listener detected upstream",
                "legacy host responded using deprecated banner",
                "arp cache poisoning suspected on " + Pick(interfaces),
                "stale lease detected for " + RandomPrivateIp(),
                "eeprom checksum mismatch on controller " + Random.Range(0, 4),
                "field unit reported cold restart at " + Pick(facilities)
            };

            if (Random.value < 0.12f) {
                return CorruptLine(Pick(rareMessages));
            }

            return Pick(rareMessages);
        }

        private string GenerateArpMessage() {
            string[] messages = {
                "arp: who-has " + RandomPrivateIp() + " tell " + RandomPrivateIp(),
                "arp: learned " + RandomPrivateIp() + " is-at " + RandomMacAddress() + " on " + Pick(interfaces),
                "arp: refreshed entry for " + RandomPrivateIp() + " lladdr " + RandomMacAddress(),
                "arpwatch: new station " + RandomPrivateIp() + " / " + RandomMacAddress(),
                "arp cache gc freed " + Random.Range(1, 12) + " stale entries"
            };

            return Pick(messages);
        }

        private string GenerateDhcpMessage() {
            string[] messages = {
                "dhcp: discover from " + RandomMacAddress() + " via " + Pick(interfaces),
                "dhcp: offer " + RandomPrivateIp() + " to " + RandomMacAddress(),
                "dhcp: request for " + RandomPrivateIp() + " from " + RandomMacAddress(),
                "dhcp: ack lease " + RandomPrivateIp() + " ttl=" + Random.Range(600, 7200) + "s",
                "dhcp: lease renewed for host-" + Random.Range(12, 998) + " at " + RandomPrivateIp()
            };

            return Pick(messages);
        }

        private string GenerateDnsMessage() {
            string[] messages = {
                "dns: query A " + Pick(services) + "." + Pick(zones) + ".mesh from " + RandomPrivateIp(),
                "dns: cached A " + Pick(services) + "." + Pick(zones) + ".mesh -> " + RandomPrivateIp(),
                "dns: negative response for " + Pick(nodeNames).ToLower() + ".legacy.mesh",
                "resolver: nameserver " + RandomPrivateIp() + " responded in " + Random.Range(4, 88) + "ms",
                "dns: ttl expired for " + Pick(services) + "." + Pick(zones) + ".mesh"
            };

            return Pick(messages);
        }

        private string GenerateInterfaceMessage() {
            string[] messages = {
                "kernel: " + Pick(interfaces) + " link up speed " + PickLinkSpeed() + " duplex full",
                "kernel: " + Pick(interfaces) + " rx=" + Random.Range(120, 9000) + " tx=" + Random.Range(80, 8000) +
                " err=" + Random.Range(0, 3),
                "kernel: " + Pick(interfaces) + " negotiated mtu " + PickMtu(),
                "driver: " + Pick(vendors) + " controller assigned irq " + Random.Range(3, 18),
                "netdev: " + Pick(interfaces) + " carrier " + (Random.value < 0.8f ? "ok" : "lost")
            };

            return Pick(messages);
        }

        private string GenerateRouteMessage() {
            string[] messages = {
                "route add " + RandomSubnet() + " via " + RandomPrivateIp() + " dev " + Pick(interfaces),
                "route del " + RandomSubnet() + " dev " + Pick(interfaces),
                "bgp-lite: neighbor " + RandomPrivateIp() + " keepalive ok",
                "ospf: lsa update from " + Pick(nodeNames) + " area 0." + Random.Range(0, 3),
                "fib: installed default via " + RandomPrivateIp() + " metric " + Random.Range(10, 90)
            };

            return Pick(messages);
        }

        private string GenerateHardwareMessage() {
            string[] messages = {
                "hwmon: psu rail +12V=" + Random.Range(11.6f, 12.3f).ToString("0.0") + "V",
                "hwmon: cpu temp=" + Random.Range(39, 74) + "C board temp=" + Random.Range(28, 51) + "C",
                "eeprom: " + Pick(vendors) + " module serial " + RandomSerial(),
                "spi0: transceiver revision " + Random.Range(1, 6) + "." + Random.Range(0, 10),
                "storage: archive cache " + Random.Range(62, 98) + "% healthy",
                "fanctrl: blower rpm=" + Random.Range(1200, 4200),
                "rtc: oscillator drift " + Random.Range(-14, 15) + "ppm",
                "adc: line noise " + Random.Range(1, 9) + "." + Random.Range(0, 9) + "mV on bus " + Random.Range(0, 4)
            };

            return Pick(messages);
        }

        private string GenerateFacilityMessage() {
            string[] messages = {
                "relay path recalculated through " + Pick(facilities),
                "telemetry relay lock acquired over " + Pick(facilities),
                "field report received from " + Pick(facilities),
                "deferred packet queue draining toward " + Pick(facilities),
                "sat uplink window opened for " + Pick(facilities)
            };

            return Pick(messages);
        }

        private string GeneratePingMessage() {
            var destination = RandomPrivateIp();

            string[] messages = {
                "icmp: echo-request to " + destination + " ttl=64 seq=" + Random.Range(100, 999),
                "icmp: echo-reply from " + destination + " time=" + Random.Range(12, 286) + "ms",
                "icmp: destination " + destination + " administratively filtered",
                "icmp: time-exceeded from " + RandomPrivateIp() + " while reaching " + destination
            };

            return Pick(messages);
        }

        private string GenerateTcpMessage() {
            var srcPort = Random.Range(1024, 65000);
            var dstPort = Pick(new[] { 22, 53, 67, 68, 80, 123, 443, 8080 });

            string[] messages = {
                "tcp: syn " + RandomPrivateIp() + ":" + srcPort + " -> " + RandomPrivateIp() + ":" + dstPort,
                "tcp: established " + RandomPrivateIp() + ":" + srcPort + " -> " + RandomPrivateIp() + ":" + dstPort,
                "tcp: fin wait on " + RandomPrivateIp() + ":" + srcPort,
                "tcp: rst from " + RandomPrivateIp() + ":" + dstPort,
                "tcp: cwnd adjusted to " + Random.Range(2, 18) + " segments"
            };

            return Pick(messages);
        }

        private string GenerateRadioMessage() {
            string[] messages = {
                "rf: beacon received az=" + Random.Range(0, 359) + " el=" + Random.Range(4, 71) + " snr=" +
                Random.Range(6, 31) + "dB",
                "rf: carrier lock on sat0 freq=" + Random.Range(2200, 2600) + "." + Random.Range(0, 9) + "MHz",
                "rf: phase correction " + Random.Range(-9, 10) + " ticks applied to uplink",
                "rf: burst demod ok frame=" + Random.Range(10000, 90000),
                "rf: handoff candidate " + Pick(nodeNames) + " rssi=" + Random.Range(-91, -51) + "dBm"
            };

            return Pick(messages);
        }

        private string CorruptLine(string input) {
            if (string.IsNullOrEmpty(input)) {
                return input;
            }

            var chars = input.ToCharArray();
            var changes = Random.Range(1, 4);
            const string glitchChars = "#$%&@!?+=*/<>";

            for (var i = 0; i < changes; i++) {
                var index = Random.Range(0, chars.Length);
                chars[index] = glitchChars[Random.Range(0, glitchChars.Length)];
            }

            return new string(chars);
        }

        private string RandomPrivateIp() {
            var range = Random.Range(0, 3);

            switch (range) {
                case 0:
                    return "10." + Random.Range(0, 256) + "." + Random.Range(0, 256) + "." + Random.Range(1, 255);
                case 1:
                    return "172." + Random.Range(16, 32) + "." + Random.Range(0, 256) + "." + Random.Range(1, 255);
                default:
                    return "192.168." + Random.Range(0, 256) + "." + Random.Range(1, 255);
            }
        }

        private string RandomSubnet() {
            var range = Random.Range(0, 3);

            switch (range) {
                case 0:
                    return "10." + Random.Range(0, 256) + "." + Random.Range(0, 256) + ".0/24";
                case 1:
                    return "172." + Random.Range(16, 32) + "." + Random.Range(0, 256) + ".0/24";
                default:
                    return "192.168." + Random.Range(0, 256) + ".0/24";
            }
        }

        private string RandomMacAddress() {
            return HexByte() + ":" + HexByte() + ":" + HexByte() + ":" + HexByte() + ":" + HexByte() + ":" + HexByte();
        }

        private string HexByte() {
            return Random.Range(0, 256).ToString("X2");
        }

        private string RandomSerial() {
            return Pick(vendors) + "-" + Random.Range(1000, 9999) + "-" + Random.Range(100000, 999999);
        }

        private string PickLinkSpeed() {
            var type = Random.Range(0, 5);

            switch (type) {
                case 0: // Dial / low-band radio
                    int[] dialRates = { 14400, 28800, 33600, 56000 };
                    return Pick(dialRates) / 1000f + "Kbps";

                case 1: // Satellite / wireless
                    var sat = Random.Range(128, 768);
                    return sat + "Kbps";

                case 2: // Fractional T1
                    var t1 = Random.Range(256, 1536);
                    return t1 + "Kbps";

                case 3: // DSL-ish
                    var dsl = Random.Range(0.3f, 1.5f);
                    return dsl.ToString("0.0") + "Mbps";

                default: // Ethernet
                    return Random.value < 0.7f ? "10Mbps" : "100Mbps";
            }
        }

        private string PickMtu() {
            string[] mtus = {
                "576",
                "1280",
                "1400",
                "1472",
                "1500"
            };

            return Pick(mtus);
        }

        private string Pick(string[] array) {
            return array[Random.Range(0, array.Length)];
        }

        private int Pick(int[] array) {
            return array[Random.Range(0, array.Length)];
        }
    }
}