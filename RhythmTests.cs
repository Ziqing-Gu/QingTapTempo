using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace QingTapTempo
{
    public static class RhythmTests
    {
        public static void WriteWave(string path, short[] samples)
        {
            using(BinaryWriter writer=new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+samples.Length*2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)2);
                writer.Write(48000);writer.Write(192000);writer.Write((short)4);writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(samples.Length*2);
                byte[] data=new byte[samples.Length*2];Buffer.BlockCopy(samples,0,data,0,data.Length);writer.Write(data);
            }
        }
        public static void Run(string directory, Action<bool,string> check)
        {
            MeterTests(directory,check);
            GroupingTests(directory,check);
            check(SampleBank.Count==17,"All 17 original-source samples are embedded and readable as stereo 48 kHz");
            HashSet<string> hashes=new HashSet<string>();
            List<double> energies=new List<double>();
            File.WriteAllText(Path.Combine(directory,"rhythm-levels.txt"),string.Empty);
            for(int pattern=1;pattern<=4;pattern++)
            {
                int selected=pattern;
                foreach(double bpm in new[]{60.0,120.0,240.0,300.0})
                {
                    RhythmSynth synth=new RhythmSynth(selected) {Bpm=bpm,Volume=1};
                    double maxError=0;int hits=0;
                    synth.OnTrigger=delegate(double beat,string id,long sample){maxError=Math.Max(maxError,Math.Abs(sample-beat*48000*60/bpm));hits++;};
                    short[] pcm=new short[(int)Math.Round(16*60/bpm*48000)*2];synth.Render(pcm);
                    check(maxError<=1.01 && hits==RhythmLibrary.Patterns[selected].Length*2,"Pattern "+selected+" / "+bpm+" BPM: two loops have every hit within 1 sample, without boundary gaps or doubled hits");
                    int peak=pcm.Max(x=>Math.Abs((int)x));
                    check(peak>2000 && peak<32767 && synth.LimitedSamples<pcm.Length*.01,"Pattern "+selected+" / "+bpm+" BPM: audible waveform, no hard clipping, less than 1% safety limiting");
                    if(bpm==120)
                    {
                        WriteWave(Path.Combine(directory,"rhythm-"+selected+"-120bpm.wav"),pcm);
                        byte[] bytes=new byte[pcm.Length*2];Buffer.BlockCopy(pcm,0,bytes,0,bytes.Length);
                        using(SHA256 sha=SHA256.Create())hashes.Add(Convert.ToBase64String(sha.ComputeHash(bytes)));
                        double sum=0;foreach(short sample in pcm)sum+=(double)sample*sample;
                        energies.Add(Math.Sqrt(sum/pcm.Length)/32768.0);
                        File.AppendAllText(Path.Combine(directory,"rhythm-levels.txt"),"Pattern "+selected+": peak="+(peak/32768.0).ToString("0.000")+", rms="+Math.Sqrt(sum/pcm.Length)/32768.0+", limited samples="+synth.LimitedSamples+Environment.NewLine);
                    }
                }
                RhythmSynth silent=new RhythmSynth(selected) {Volume=0};short[] silence=new short[96000];silent.Render(silence);
                check(silence.All(x=>x==0),"Pattern "+selected+": volume zero is exact silence");
                RhythmSynth whole=new RhythmSynth(selected) {Volume=.55};short[] expected=new short[192000];whole.Render(expected);
                RhythmSynth blocked=new RhythmSynth(selected) {Volume=.55};short[] actual=new short[192000];
                for(int offset=0;offset<actual.Length;offset+=512){short[] block=new short[Math.Min(512,actual.Length-offset)];blocked.Render(block);Array.Copy(block,0,actual,offset,block.Length);}
                check(expected.SequenceEqual(actual),"Pattern "+selected+": render result is independent of audio buffer boundaries");
                RhythmSynth changing=new RhythmSynth(selected) {Bpm=120};double error=0;
                changing.OnTrigger=delegate(double beat,string id,long sample){double t=beat<2?beat*.5:1+(beat-2)*2.0/3;error=Math.Max(error,Math.Abs(sample-t*48000));};
                changing.Render(new short[96000]);changing.Bpm=90;changing.Render(new short[48000*5*2]);
                check(error<=1.01,"Pattern "+selected+": live 120 to 90 BPM change preserves phase and sample-accurate hit times");
            }
            check(energies.Max()/energies.Min()<1.15,"Four rhythm choices have RMS levels within 1.22 dB at 120 BPM");
            check(hashes.Count==4,"All four rhythm choices produce distinct audio");
            check(RhythmLibrary.Patterns[4].Any(x=>Math.Abs(x.Beat-2.0/3)<1e-9),"Shuffle uses a true 2:1 triplet subdivision");
        }
        private static void MeterTests(string directory, Action<bool,string> check)
        {
            foreach(int beats in RhythmLibrary.BeatOptions)
            {
                RhythmSynth click=new RhythmSynth(0) {BeatsPerBar=beats,Bpm=120};
                click.Render(new short[beats*48000*2]);
                check(click.BeatCount==2*beats && click.LastBeat==beats-1,"Classic click / "+beats+" beats: two complete bars and final beat light");
            }
            foreach(int beats in RhythmLibrary.BeatOptions)
            for(int pattern=1;pattern<=4;pattern++)
            {
                DrumEvent[] events=RhythmLibrary.GetPattern(pattern,beats);
                string context="Pattern "+pattern+" / "+beats+" beats";
                check(events.Length>0 && events.All(e=>e.Beat>=0 && e.Beat<2*beats) && events.Zip(events.Skip(1),(a,b)=>a.Beat<=b.Beat).All(x=>x),context+": events sorted and contained in two bars");
                check(events.Any(e=>e.Beat==0 && e.Sample.Contains("kick")) && events.Any(e=>e.Beat==beats && e.Sample.Contains("kick")),context+": both bar downbeats have a kick");
                foreach(double bpm in new[]{120.0,299.9})
                {
                    RhythmSynth synth=new RhythmSynth(pattern) {BeatsPerBar=beats,Bpm=bpm,Volume=1};
                    int hits=0;double error=0;
                    synth.OnTrigger=delegate(double beat,string id,long sample){hits++;error=Math.Max(error,Math.Abs(sample-beat*60/bpm*48000));};
                    short[] pcm=new short[(int)Math.Ceiling(4*beats*60/bpm*48000-1e-6)*2];synth.Render(pcm);
                    check(hits==2*events.Length && error<=1.01 && synth.BeatCount==4*beats && synth.LastBeat==beats-1,context+" / "+bpm+": two loops, accurate hits and matching beat lights");
                    check(pcm.Any(x=>x!=0) && pcm.All(x=>Math.Abs((int)x)<32767),context+" / "+bpm+": audible and no hard clipping");
                    if(bpm==120 && (beats==3 || beats==6))WriteWave(Path.Combine(directory,"rhythm-"+pattern+"-"+beats+"beats.wav"),pcm);
                }
                RhythmSynth changed=new RhythmSynth(pattern) {BeatsPerBar=beats};changed.Render(new short[22222]);
                int next=beats%12+1; changed.BeatsPerBar=next;double first=-1;long firstSample=-1;
                changed.OnTrigger=delegate(double beat,string id,long sample){if(first<0){first=beat;firstSample=sample;}};
                short[] actual=new short[60000];changed.Render(actual);
                RhythmSynth fresh=new RhythmSynth(pattern) {BeatsPerBar=next};short[] expected=new short[actual.Length];fresh.Render(expected);
                check(first==0 && firstSample==0 && actual.SequenceEqual(expected),context+": meter change clears prior voices and restarts on first beat");
                RhythmSynth unaccented=new RhythmSynth(pattern) {BeatsPerBar=beats,Accent=false};short[] plain=new short[beats*48000*2];unaccented.Render(plain);
                RhythmSynth accented=new RhythmSynth(pattern) {BeatsPerBar=beats,Accent=true};short[] strong=new short[plain.Length];accented.Render(strong);
                check(!plain.Take(1000).SequenceEqual(strong.Take(1000)) && !plain.Skip(beats*48000).Take(1000).SequenceEqual(strong.Skip(beats*48000).Take(1000)),context+": accent changes audio at both bar starts");
                if(pattern==4)check(events.Any(e=>Math.Abs(e.Beat-2.0/3)<1e-9),context+": true triplet swing is retained");
            }
        }
        private static void GroupingTests(string directory,Action<bool,string> check)
        {
            int[] meters={5,7,9,11};
            int[][] groups={new[]{3,2},new[]{4,3},new[]{3,3,3},new[]{4,4,3}};
            int[][] kicks={new[]{0,3},new[]{0,2,4},new[]{0,3,6},new[]{0,2,4,6,8}};
            int[][] starts={new[]{0,3},new[]{0,4},new[]{0,3,6},new[]{0,4,8}};
            for(int m=0;m<meters.Length;m++)
            {
                int beats=meters[m];int[] expectedKicks=kicks[m],expectedStarts=starts[m];
                check(RhythmLibrary.Groups(beats).SequenceEqual(groups[m]),beats+" beats: grouping matches user's phrase");
                check(Enumerable.Range(0,beats).Where(b=>RhythmLibrary.IsGroupStart(b,beats)).SequenceEqual(expectedStarts),beats+" beats: group boundaries match explicit musical fixture");
                for(int pattern=1;pattern<=4;pattern++)
                {
                    DrumEvent[] events=RhythmLibrary.GetPattern(pattern,beats);
                    for(int bar=0;bar<2;bar++)
                    {
                        int start=bar*beats;
                        var core=events.Where(e=>e.Beat>=start && e.Beat<start+beats && Math.Abs(e.Beat-Math.Round(e.Beat))<1e-8);
                        int[] actualKicks=core.Where(e=>e.Sample.Contains("kick")).Select(e=>(int)e.Beat-start).ToArray();
                        int[] snares=core.Where(e=>e.Sample.Contains("snare")).Select(e=>(int)e.Beat-start).ToArray();
                        check(actualKicks.SequenceEqual(expectedKicks) && snares.SequenceEqual(Enumerable.Range(0,beats).Except(expectedKicks)),"Pattern "+pattern+" / "+beats+" beats / bar "+bar+": exact dong/da positions, no straight alternate-beat fallback");
                    }
                    var triggered=new List<double>();
                    var synth=new RhythmSynth(pattern){Bpm=120,BeatsPerBar=beats};
                    synth.OnTrigger=delegate(double beat,string id,long sample){if(id.Contains("kick") && Math.Abs(beat-Math.Round(beat))<1e-8)triggered.Add(beat);};
                    var pcm=new short[beats*48000*2];synth.Render(pcm);
                    check(triggered.SequenceEqual(expectedKicks.Select(b=>(double)b).Concat(expectedKicks.Select(b=>(double)(b+beats)))),"Pattern "+pattern+" / "+beats+" beats: rendered kick schedule matches spoken phrase across bar boundary");
                    WriteWave(Path.Combine(directory,"grouped-"+beats+"-pattern-"+pattern+".wav"),pcm);
                }
                var accented=new RhythmSynth(0){BeatsPerBar=beats,Accent=true};var plain=new RhythmSynth(0){BeatsPerBar=beats,Accent=false};
                var strong=new short[beats*48000];var weak=new short[strong.Length];accented.Render(strong);plain.Render(weak);
                for(int beat=0;beat<beats;beat++)
                {
                    bool changed=!strong.Skip(beat*48000).Take(2800).SequenceEqual(weak.Skip(beat*48000).Take(2800));
                    check(changed==expectedStarts.Contains(beat),beats+" beat click: accent belongs only at beat "+(beat+1)+" when it starts a group");
                }
                check(!strong.Take(2800).SequenceEqual(strong.Skip(expectedStarts[1]*48000).Take(2800)),beats+" beat click: bar downbeat and secondary group head have distinct tones");
            }
        }
    }
}
