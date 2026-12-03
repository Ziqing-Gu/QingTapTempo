using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace QingTapTempo
{
    public sealed class DrumEvent
    {
        public readonly double Beat, Velocity;
        public readonly string Sample;
        public readonly int ChokeGroup;
        public DrumEvent(double beat, string sample, double velocity, int choke) { Beat = beat; Sample = sample; Velocity = velocity; ChokeGroup = choke; }
    }
    public static class RhythmLibrary
    {
        public static readonly string[] Names = { "经典节拍音", "电子 01 · 踩拍律动", "电子 02 · 切分碎拍", "原声 01 · 流行摇滚", "原声 02 · Shuffle" };
        public static readonly string[] Descriptions = {
            "清晰的单拍提示，可自由选择每小节拍数。",
            "合成鼓组 · 每拍底鼓与反拍踩镲",
            "合成鼓组 · 切分底鼓与十六分踩镲",
            "川鼓 CHUAN · 八分踩镲与自然军鼓",
            "川鼓 CHUAN · 三连音摇摆与叮叮镲"
        };
        public static readonly DrumEvent[][] Patterns = Build();
        public static readonly int[] BeatOptions = Enumerable.Range(1,12).ToArray();
        private static readonly Dictionary<int,int[]> Groupings = new Dictionary<int,int[]> {
            {5,new[]{3,2}}, {7,new[]{4,3}}, {9,new[]{3,3,3}}, {11,new[]{4,4,3}}
        };
        private static readonly Dictionary<int, DrumEvent[][]> MeterPatterns = BuildMeters();
        public static bool HasGrouping(int beats) { return Groupings.ContainsKey(beats); }
        public static int[] Groups(int beats) { return HasGrouping(beats) ? Groupings[beats] : new[]{beats}; }
        public static bool IsGroupStart(int beat,int beats)
        {
            if(beat==0)return true;
            if(!HasGrouping(beats))return false;
            int start=0;foreach(int size in Groupings[beats]){start+=size;if(beat==start && start<beats)return true;}
            return false;
        }
        private static bool GroupKick(int beat,int beats)
        {
            foreach(int size in Groupings[beats]) { if(beat<size)return beat==0 || (size==4 && beat==2); beat-=size; }
            return false;
        }
        public static string Describe(int pattern, int beats)
        {
            string grouping=HasGrouping(beats)?" · "+string.Join("+",Groups(beats).Select(n=>n.ToString()).ToArray()):"";
            if(pattern==0)return HasGrouping(beats)?"经典节拍音 · 每小节 "+beats+" 拍"+grouping+" · 首拍与组首拍重音":Descriptions[0];
            string sound=pattern==1 && HasGrouping(beats)?"合成鼓组 · 分组底鼓与反拍踩镲":Descriptions[pattern];
            return sound+" · 每小节 "+beats+" 拍"+grouping+" · 两小节循环";
        }
        public static DrumEvent[] GetPattern(int pattern, int beats) { return MeterPatterns[beats][pattern]; }
        private static Dictionary<int, DrumEvent[][]> BuildMeters()
        {
            var result = new Dictionary<int, DrumEvent[][]>();
            for (int beats = 1; beats <= 12; beats++) result.Add(beats, beats == 4 ? Patterns : BuildMeter(beats));
            return result;
        }
        // Beats are the user's BPM pulses, not an implicit denominator (six pulses is not 6/8).
        // Explicit odd-meter groups follow the user's spoken kick/snare phrases.
        // Four-beat groups contain two kick/snare pairs; three-beat groups are kick/snare/snare.
        private static bool Backbeat(int beat, int beats) { return beats == 3 ? beat > 0 : beats == 6 ? beat % 3 == 2 : beat % 2 == 1; }
        private static DrumEvent[][] BuildMeter(int beats)
        {
            var result = new DrumEvent[5][]; result[0] = new DrumEvent[0];
            for (int pattern = 1; pattern <= 4; pattern++)
            {
                var e = new List<DrumEvent>();
                for (int bar = 0; bar < 2; bar++)
                {
                    double start = bar * beats;
                    for (int b = 0; b < beats; b++)
                    {
                        bool grouped=HasGrouping(beats);
                        double t = start + b; bool back = grouped?!GroupKick(b,beats):Backbeat(b, beats);
                        bool kick = grouped?GroupKick(b,beats):b == 0 || (beats == 6 ? b == 3 : !back && b % 2 == 0);
                        double weight=grouped && !IsGroupStart(b,beats)?.82:1.0;
                        if (pattern == 1)
                        {
                            if(!grouped || kick)Add(e,t,"e_kick",.93*weight,0);
                            Add(e,t,"e_hat",.45,1); Add(e,t+.5,"e_open",b==beats-1?.38:.65,1);
                            if (back) { Add(e,t,"e_snare",grouped?.70:.84,0); Add(e,t,"e_perc",.24,0); }
                        }
                        else if (pattern == 2)
                        {
                            if (kick) Add(e,t,"e_kick",grouped?.96*weight:b==0?.96:.80,0);
                            if (back) Add(e,t,"e_snare",grouped?.72:.88,0);
                            if (b == beats-1) Add(e,t+.5,"e_kick",grouped?.38:.75,0);
                            for (int s = 0; s < 4; s++)
                            {
                                if (b == beats-1 && s == 1) continue;
                                Add(e,t+s*.25,b==beats-1&&s==2?"e_open":"e_hat",s==0?.59:s==2?.45:.25,1);
                            }
                            if (b%2==1) Add(e,t+.75,"e_perc",.39,0);
                        }
                        else if (pattern == 3)
                        {
                            if (kick) Add(e,t,bar==0?"a_kick1":"a_kick2",.93*weight,0);
                            if (back) Add(e,t,(bar+b)%2==0?"a_snare2":"a_snare1",grouped?.75:.93,0);
                            Add(e,t,"a_hat1",.78,2); Add(e,t+.5,bar==1&&b==beats-1?"a_open":"a_hat2",.48,2);
                        }
                        else
                        {
                            Add(e,t,"a_ride",kick?.85:.70,0); Add(e,t+2.0/3,"a_ride",.43,0);
                            if (kick) Add(e,t,b==0?"a_kick1":"a_kick2",.86*weight,0);
                            if (back) { Add(e,t,bar==0?"a_drysnare1":"a_drysnare2",grouped?.74:.90,0); Add(e,t,"a_hat1",.32,2); }
                        }
                    }
                    // A one-beat bar keeps a recognizable kick/snare answer within its pulse.
                    if (beats == 1) Add(e,start+(pattern==4?2.0/3:.5),pattern<=2?"e_snare":pattern==3?"a_snare1":"a_drysnare1",.72,0);
                    if (pattern == 2) Add(e,start+beats-.25,"e_snare",bar==0?.23:.19,0);
                    if (bar == 1)
                    {
                        if (pattern == 1) { Add(e,start+beats-.5,"e_lowperc",.20,0); Add(e,start+beats-.25,"e_lowperc",.44,0); }
                        if (pattern == 3) { Add(e,start+beats-.5,"a_kick2",HasGrouping(beats)?.38:.67,0); Add(e,start+beats-.25,"a_ghost",.29,0); }
                        if (pattern == 4) Add(e,start+beats-1+2.0/3,"a_ghost",.28,0);
                    }
                }
                result[pattern] = e.OrderBy(x=>x.Beat).ToArray();
            }
            return result;
        }
        private static void Add(List<DrumEvent> events, double beat, string sample, double velocity, int choke) { events.Add(new DrumEvent(beat, sample, velocity, choke)); }
        private static DrumEvent[][] Build()
        {
            DrumEvent[][] patterns = new DrumEvent[5][]; patterns[0] = new DrumEvent[0];
            List<DrumEvent> e = new List<DrumEvent>();
            // Two-bar four-on-the-floor contour: quarter kicks, backbeats and offbeat hats.
            // Uses the project's original synthesized electronic drum bank.
            for (int b = 0; b < 8; b++)
            {
                Add(e,b,"e_kick",.93,0); Add(e,b,"e_hat",.45,1); Add(e,b+.5,"e_open",b==3||b==7?.38:.65,1);
                if (b%2==1) { Add(e,b,"e_snare",.84,0); Add(e,b,"e_perc",.24,0); }
            }
            Add(e,7.5,"e_lowperc",.20,0); Add(e,7.75,"e_lowperc",.44,0);
            patterns[1] = e.OrderBy(x=>x.Beat).ToArray(); e = new List<DrumEvent>();
            double[] kicks = {0,1.5,2.75,4,4.75,6,6.5};
            for(int i=0;i<kicks.Length;i++) Add(e,kicks[i],"e_kick",i%3==0?.96:.80,0);
            for(int b=1;b<8;b+=2) Add(e,b,"e_snare",.88,0);
            Add(e,3.75,"e_snare",.23,0); Add(e,6.75,"e_snare",.19,0);
            for(int s=0;s<32;s++)
            {
                if (s==13 || s==29) continue;
                double v=s%4==0?.59:s%2==0?.45:.25;
                Add(e,s*.25,s==14||s==30?"e_open":"e_hat",v,1);
            }
            foreach(double beat in new[]{1.75,3.5,5.75,7.5}) Add(e,beat,"e_perc",.39,0);
            Add(e,2.5,"e_lowperc",.28,0); Add(e,6.25,"e_lowperc",.22,0);
            patterns[2] = e.OrderBy(x=>x.Beat).ToArray(); e = new List<DrumEvent>();
            double[] acousticKicks={0,2,2.5,4,5.75,6};
            for(int i=0;i<acousticKicks.Length;i++) Add(e,acousticKicks[i],i%2==0?"a_kick1":"a_kick2",i==2||i==4?.67:.93,0);
            for(int b=1;b<8;b+=2) Add(e,b,b==1||b==5?"a_snare1":"a_snare2",.93,0);
            for(int s=0;s<16;s++) Add(e,s*.5,s==15?"a_open":s%2==0?"a_hat1":"a_hat2",s%2==0?.78:.48,2);
            Add(e,6.75,"a_ghost",.29,0);
            patterns[3]=e.OrderBy(x=>x.Beat).ToArray(); e=new List<DrumEvent>();
            for(int b=0;b<8;b++)
            {
                Add(e,b,"a_ride",b%2==0?.85:.70,0); Add(e,b+2.0/3.0,"a_ride",.43,0);
                if(b%2==0) Add(e,b,b==0||b==4?"a_kick1":"a_kick2",.86,0);
                else { Add(e,b,b==1||b==5?"a_drysnare1":"a_drysnare2",.90,0); Add(e,b,"a_hat1",.32,2); }
            }
            Add(e,5+2.0/3.0,"a_kick2",.58,0);
            Add(e,2+2.0/3.0,"a_ghost",.25,0); Add(e,6+2.0/3.0,"a_ghost",.28,0);
            patterns[4]=e.OrderBy(x=>x.Beat).ToArray();
            return patterns;
        }
    }
    public static class SampleBank
    {
        private static readonly Dictionary<string,float[]> Samples = Load();
        public static int Count { get { return Samples.Count; } }
        public static float[] Get(string id) { return Samples[id]; }
        private static Dictionary<string,float[]> Load()
        {
            Dictionary<string,float[]> result = new Dictionary<string,float[]>();
            Assembly assembly=Assembly.GetExecutingAssembly();
            foreach(string name in assembly.GetManifestResourceNames())
            {
                if(!name.StartsWith("Samples.") || !name.EndsWith(".wav")) continue;
                using(Stream stream=assembly.GetManifestResourceStream(name))
                using(BinaryReader reader=new BinaryReader(stream))
                {
                    if(new string(reader.ReadChars(4))!="RIFF")throw new InvalidDataException("Invalid sample resource");
                    reader.ReadUInt32(); if(new string(reader.ReadChars(4))!="WAVE")throw new InvalidDataException("Invalid WAVE resource");
                    ushort format=0,channels=0,bits=0;uint rate=0;byte[] data=null;
                    while(stream.Position+8<=stream.Length)
                    {
                        string chunk=new string(reader.ReadChars(4));uint size=reader.ReadUInt32();long next=stream.Position+size+(size%2);
                        if(next>stream.Length)throw new InvalidDataException("Truncated sample resource");
                        if(chunk=="fmt ") {format=reader.ReadUInt16();channels=reader.ReadUInt16();rate=reader.ReadUInt32();reader.ReadUInt32();reader.ReadUInt16();bits=reader.ReadUInt16();}
                        else if(chunk=="data")data=reader.ReadBytes((int)size);
                        stream.Position=next;
                    }
                    if(format!=1||channels!=2||bits!=16||rate!=48000||data==null||data.Length%4!=0)throw new InvalidDataException("Sample must be stereo PCM16 / 48 kHz");
                    float[] values=new float[data.Length/2];
                    for(int i=0;i<values.Length;i++)values[i]=(short)(data[2*i]|(data[2*i+1]<<8))/32768f;
                    result.Add(name.Substring(8,name.Length-12),values);
                }
            }
            if(result.Count!=17)throw new InvalidDataException("Incomplete embedded drum bank");
            return result;
        }
    }
    public sealed class RhythmSynth
    {
        private sealed class Voice { public float[] Data; public int Position, Choke, Release=-1; public double Gain; }
        private readonly List<Voice> voices = new List<Voice>();
        private ClickSynth click = new ClickSynth();
        private short[] mono;
        private readonly int pattern;
        private DrumEvent[] events;
        private int activeBeats;
        private int eventIndex,cycle;
        private double beatPosition;
        private long beatCount,sampleCount,lastBeatSample;
        private int lastBeat=-1;
        public double Bpm=120,Volume=.55;
        public int BeatsPerBar=4;
        public bool Accent=true;
        public Action<double,string,long> OnTrigger;
        public long LimitedSamples { get; private set; }
        public int LastBeat { get { return pattern==0?click.LastBeat:lastBeat; } }
        public long BeatCount { get { return pattern==0?click.BeatCount:beatCount; } }
        public long SampleCount { get { return pattern==0?click.SampleCount:sampleCount; } }
        public long LastBeatSample { get { return pattern==0?click.LastBeatSample:lastBeatSample; } }
        public RhythmSynth(int selectedPattern)
        {
            if(selectedPattern<0||selectedPattern>=RhythmLibrary.Patterns.Length)throw new ArgumentOutOfRangeException("selectedPattern");
            pattern=selectedPattern;events=RhythmLibrary.Patterns[pattern];
            if(pattern>0) { int initialized=SampleBank.Count; }
        }
        private void Trigger(DrumEvent hit)
        {
            if(hit.ChokeGroup>0) foreach(Voice voice in voices) if(voice.Choke==hit.ChokeGroup && voice.Release<0)voice.Release=96;
            double local=hit.Beat%activeBeats;
            double accent=!Accent?1.0:Math.Abs(local)<1e-8?1.06:
                Math.Abs(local-Math.Round(local))<1e-8 && RhythmLibrary.IsGroupStart((int)Math.Round(local),activeBeats)?1.04:1.0;
            voices.Add(new Voice {Data=SampleBank.Get(hit.Sample),Gain=hit.Velocity*accent,Choke=hit.ChokeGroup});
            if(OnTrigger!=null)OnTrigger(cycle*2*activeBeats+hit.Beat,hit.Sample,sampleCount);
        }
        private double Limit(double sample)
        {
            double absolute=Math.Abs(sample);
            if(absolute<=.90)return sample;
            LimitedSamples++;double excess=absolute-.90;
            return Math.Sign(sample)*(.90+excess/(1+excess/.099));
        }
        public void Render(short[] output)
        {
            if(output.Length%2!=0)throw new ArgumentException("Stereo output requires paired samples");
            int frames=output.Length/2;
            int beats=Math.Max(1,Math.Min(12,BeatsPerBar));
            if(activeBeats!=beats)
            {
                activeBeats=beats;events=RhythmLibrary.GetPattern(pattern,beats);
                voices.Clear();eventIndex=0;cycle=0;beatPosition=0;beatCount=0;sampleCount=0;lastBeatSample=0;lastBeat=-1;
                click=new ClickSynth();
            }
            if(pattern==0)
            {
                if(mono==null||mono.Length!=frames)mono=new short[frames];
                click.Bpm=Bpm;click.Volume=Volume;click.BeatsPerBar=beats;click.Accent=Accent;click.Render(mono);
                for(int i=0;i<frames;i++){output[2*i]=mono[i];output[2*i+1]=mono[i];}return;
            }
            double increment=Math.Max(20,Math.Min(300,Bpm))/(60.0*48000);
            double balance=pattern==1?.50:pattern==2?.57:pattern==3?1.25:1.28;
            double gain=Math.Max(0,Math.Min(1,Volume))*.70*balance;
            for(int frame=0;frame<frames;frame++)
            {
                if(beatPosition+1e-9>=beatCount){lastBeat=(int)(beatCount%activeBeats);lastBeatSample=sampleCount;beatCount++;}
                while(beatPosition+1e-9>=cycle*2*activeBeats+events[eventIndex].Beat)
                {
                    Trigger(events[eventIndex]);eventIndex++;
                    if(eventIndex==events.Length){eventIndex=0;cycle++;}
                }
                double left=0,right=0;
                for(int v=voices.Count-1;v>=0;v--)
                {
                    Voice voice=voices[v];double voiceGain=voice.Gain;
                    if(voice.Release>=0)voiceGain*=voice.Release/96.0;
                    left+=voice.Data[voice.Position++]*voiceGain;right+=voice.Data[voice.Position++]*voiceGain;
                    if(voice.Release>0)voice.Release--;
                    if(voice.Position>=voice.Data.Length||voice.Release==0)voices.RemoveAt(v);
                }
                output[2*frame]=(short)Math.Round(Limit(left*gain)*32767);
                output[2*frame+1]=(short)Math.Round(Limit(right*gain)*32767);
                beatPosition+=increment;sampleCount++;
            }
        }
    }
}
