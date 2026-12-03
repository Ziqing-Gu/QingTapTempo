using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using QingTapTempo;
class ExportPatterns {
    static void Main(string[] args) {
        var patterns = RhythmLibrary.BeatOptions.ToDictionary(beats => beats.ToString(), beats => Enumerable.Range(0,5).Select(p => RhythmLibrary.GetPattern(p,beats).Select(e => new { beat=e.Beat, sample=e.Sample, velocity=e.Velocity, choke=e.ChokeGroup }).ToArray()).ToArray());
        File.WriteAllText(args[0], new JavaScriptSerializer().Serialize(patterns), new UTF8Encoding(false));
        var groups=RhythmLibrary.BeatOptions.ToDictionary(beats=>beats.ToString(),beats=>RhythmLibrary.Groups(beats));
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(args[0]),"meters.json"),new JavaScriptSerializer().Serialize(groups),new UTF8Encoding(false));
    }
}
