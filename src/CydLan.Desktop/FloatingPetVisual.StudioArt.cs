using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;

namespace CydLan.Desktop;

public sealed partial class FloatingPetVisual
{
    private sealed record PartDrawing(Geometry Shape, Geometry? Detail);

    private static PartDrawing Part(string shape, string? detail = null)
    {
        static Geometry Parse(string path)
        {
            var geometry = Geometry.Parse(path);
            geometry.Freeze();
            return geometry;
        }

        return new(Parse(shape), detail is null ? null : Parse(detail));
    }

    private static readonly Dictionary<string, PartDrawing> BodiesArtwork = new(StringComparer.Ordinal)
    {
        ["trex"] = Part("M-17,17 Q-22,11 -17,1 L-15,-5 Q-24,-9 -22,-20 Q-20,-28 -10,-28 H12 Q23,-28 25,-18 L27,-10 Q24,-2 14,-3 H9 Q21,5 17,14 Q13,23 1,23 Q-11,23 -17,17Z"),
        ["triceratops"] = Part("M-21,7 L-25,1 L-24,-7 L-27,-14 L-22,-20 L-16,-20 L-11,-26 L-5,-24 L0,-27 L5,-24 L11,-26 L16,-20 H22 L27,-14 L24,-7 L25,1 L21,7 Q22,16 13,20 L0,23 L-13,20 Q-22,16 -21,7Z"),
        ["brachiosaurus"] = Part("M-22,15 Q-25,6 -16,2 L-10,-1 L-11,-15 Q-19,-18 -18,-28 Q-17,-37 -7,-37 H8 Q17,-37 17,-29 Q18,-20 11,-17 L11,-1 Q21,2 23,10 Q25,22 11,23 H-10 Q-19,22 -22,15Z"),
        ["ankylosaurus"] = Part("M-28,8 Q-29,2 -25,-4 L-28,-9 L-22,-11 L-20,-17 L-14,-16 L-9,-20 L-3,-17 L3,-20 L9,-17 L14,-16 L20,-17 L22,-11 L28,-9 L25,-4 Q30,3 28,9 Q25,18 14,18 H-14 Q-25,18 -28,8Z"),
        ["spinosaurus"] = Part("M-20,15 Q-24,8 -18,0 L-15,-8 Q-21,-15 -18,-23 Q-16,-29 -8,-29 H6 Q12,-29 15,-23 L25,-20 Q30,-17 28,-12 Q27,-7 19,-6 L10,-6 Q10,1 17,8 Q22,17 12,21 H-9 Q-17,21 -20,15Z"),
        ["parasaurolophus"] = Part("M-22,16 Q-24,8 -15,3 L-7,-2 L-11,-12 Q-15,-17 -12,-24 Q-9,-31 2,-30 Q11,-30 15,-24 L22,-21 Q26,-16 23,-12 Q20,-8 9,-9 L10,1 Q22,5 23,14 Q23,22 12,23 H-10 Q-18,23 -22,16Z"),
        ["carnotaurus"] = Part("M-18,17 Q-24,10 -17,2 L-12,-4 Q-19,-7 -20,-16 Q-21,-24 -11,-27 Q0,-30 9,-25 L16,-26 Q24,-24 25,-15 L24,-9 Q21,-3 12,-3 Q22,4 17,16 Q13,22 1,22 Q-12,23 -18,17Z"),
        ["velociraptor"] = Part("M-17,18 Q-22,9 -15,3 L-8,-2 L-11,-10 Q-20,-13 -18,-21 Q-16,-29 -6,-30 Q3,-31 10,-24 L22,-22 Q27,-20 26,-15 Q23,-9 8,-8 L9,0 Q19,7 15,16 Q12,22 3,23 H-7 Q-13,23 -17,18Z"),
        ["dumpling"] = Part("M-21,18 Q-25,8 -19,-1 Q-10,-10 0,-20 Q9,-10 19,-1 Q26,8 21,18 Q10,23 -10,22Z"),
        ["pillow"] = Part("M-21,-17 Q-12,-12 0,-14 Q12,-12 21,-17 Q17,0 21,17 Q0,12 -21,17 Q-17,0 -21,-17Z"),
        ["lantern"] = Part("M-14,-19 H14 Q25,-9 22,6 Q21,15 13,19 H-13 Q-24,14 -23,3 Q-24,-11 -14,-19Z"),
        ["pancake"] = Part("M-25,4 Q-24,-12 0,-11 Q24,-12 25,4 L24,9 Q19,18 0,17 Q-24,17 -25,9Z"),
        ["pinecone"] = Part("M0,-22 L10,-16 L9,-11 L19,-8 L16,-3 L23,1 L19,7 L22,12 L13,19 L0,22 L-13,19 L-22,12 L-19,7 L-23,1 L-16,-3 L-19,-8 L-9,-11 L-10,-16Z"),
        ["crescent"] = Part("M10,-21 Q-22,-24 -24,1 Q-25,21 2,22 Q18,20 24,8 Q10,15 7,2 Q2,-11 10,-21Z"),
        ["toast"] = Part("M-19,17 L-19,-4 Q-28,-15 -16,-20 Q0,-25 16,-20 Q28,-15 19,-4 V17 Q0,21 -19,17Z"),
        ["jellybean"] = Part("M-23,-3 Q-19,-19 -7,-18 Q1,-19 7,-9 Q14,-4 20,-13 Q29,-7 21,9 Q11,23 -7,17 Q-26,14 -23,-3Z"),
        ["snowball"] = Part("M0,-22 Q10,-24 15,-17 Q24,-17 23,-7 Q28,0 21,8 Q24,17 14,17 Q8,24 0,21 Q-9,24 -15,17 Q-24,17 -21,8 Q-28,0 -23,-7 Q-24,-17 -15,-17 Q-10,-24 0,-22Z"),
        ["muffin"] = Part("M-21,0 Q-29,-9 -19,-16 Q-12,-22 -7,-20 Q1,-27 8,-20 Q20,-22 24,-11 Q27,-5 20,0 L15,18 H-15Z"),
        ["boba"] = Part("M-18,-17 H18 L15,19 Q0,22 -15,19Z M-19,-17 Q0,-23 19,-17Z"),
        ["hexagon"] = Part("M-12,-20 H12 L24,0 L12,20 H-12 L-24,0Z"),
        ["crownbody"] = Part("M-21,18 L-23,-14 L-10,-4 L0,-21 L10,-4 L23,-14 L21,18 Q0,22 -21,18Z"),
        ["cactus"] = Part("M-14,20 V-14 Q-14,-23 0,-23 Q14,-23 14,-14 V-3 H20 Q25,-3 25,-10 V-14 Q25,-18 21,-18 Q18,-18 18,-14 V-9 H14 V20 Q0,22 -14,20Z M-14,-1 H-20 Q-25,-1 -25,-8 V-12 Q-25,-16 -21,-16 Q-18,-16 -18,-12 V-7 H-14Z"),
        ["teapotbody"] = Part("M-19,16 Q-25,2 -18,-12 Q-10,-21 0,-21 Q10,-21 18,-12 Q25,2 19,16 Q0,22 -19,16Z"),
        ["cloudpuff"] = Part("M-22,10 Q-28,2 -21,-6 Q-20,-19 -7,-19 Q0,-26 10,-19 Q23,-18 22,-5 Q29,3 21,12 Q10,21 -10,20 Q-21,19 -22,10Z"),
        ["bellbody"] = Part("M-15,-12 Q-15,-22 0,-22 Q15,-22 15,-12 L22,14 Q23,20 16,20 H-16 Q-23,20 -22,14Z"),
        ["diamondbody"] = Part("M0,-23 L23,-3 L14,19 H-14 L-23,-3Z"),
        ["stegosaurus"] = Part("M-21,12 Q-25,3 -19,-4 Q-17,-6 -13,-8 Q-13,-21 0,-22 Q13,-21 14,-9 Q25,-6 25,7 Q24,18 10,20 H-9 Q-17,19 -21,12Z"),
    };

    private static readonly Dictionary<string, PartDrawing> FeetArtwork = new(StringComparer.Ordinal)
    {
        ["dinotoes"] = Part("M-5,-5 H3 L5,-1 L10,2 L9,4 L5,3 L6,6 H3 L1,3 L-1,6 L-4,5 L-3,2 L-7,3 L-8,1 L-5,-1Z", "M-2,-1 V2 M2,-1 L4,2"),
        ["sauropodfeet"] = Part("M-5,-6 H5 L6,2 Q8,6 3,6 H-4 Q-7,6 -6,2Z", "M-3,5 V2 M0,6 V2 M3,5 V2"),
        ["raptorclaws"] = Part("M-5,-6 H2 L4,-1 L8,-4 Q11,-3 9,1 L5,3 L8,5 L6,7 L1,4 L-1,7 L-4,6 L-3,2 L-7,3 L-8,1 L-5,-2Z", "M3,2 L7,-1 M-1,1 V4"),
        ["sandals"] = Part("M-6,1 Q-5,-3 0,-3 Q6,-3 7,1 L7,4 Q0,6 -6,4Z", "M-3,-2 L1,3 M2,-2 L5,3"),
        ["rainboots"] = Part("M-4,-5 H4 V0 Q9,0 8,5 H-5Z", "M-4,3 H7"),
        ["ballet"] = Part("M-5,-3 L1,-2 Q8,-1 7,3 Q3,6 -4,4Z", "M-3,-4 L3,2 M3,-4 L-2,2"),
        ["hooves"] = Part("M-4,-4 H4 L6,4 Q3,6 0,4 Q-3,6 -6,4Z", "M0,1 V4"),
        ["icecleats"] = Part("M-6,-2 Q0,-5 6,-1 L7,2 L4,6 L2,3 L-1,6 L-3,3 L-6,5Z", "M-5,1 H6"),
        ["duckfeet"] = Part("M-3,-4 H2 L7,3 L4,5 L1,3 L-2,5 L-6,3Z", "M0,-1 V2"),
        ["pokosocks"] = Part("M-4,-5 H4 V0 Q8,1 7,4 Q3,6 -4,4Z", "M-4,-2 H4 M-4,0 H4"),
        ["crawler"] = Part("M-7,0 Q-7,-4 -3,-4 H4 Q8,-4 8,0 V2 Q8,5 4,5 H-3 Q-7,5 -7,2Z", "M-4,-2 V3 M0,-2 V3 M4,-2 V3"),
        ["corksoles"] = Part("M-5,-4 Q-1,-3 1,0 Q7,-1 8,3 V5 H-6Z", "M-5,3 H7"),
        ["snowshoes"] = Part("M-7,2 Q-7,-1 -1,-2 H4 Q9,-1 9,2 Q9,5 3,5 H-2 Q-7,5 -7,2Z", "M-4,0 L2,4 M0,-1 L6,3 M-3,4 L3,0"),
    };

    private static readonly Dictionary<string, PartDrawing> EarsArtwork = new(StringComparer.Ordinal)
    {
        ["koala"] = Part("M-7,3 C-13,-8 0,-16 5,-7 Q11,-3 6,5Z", "M-4,1 Q-9,-7 -2,-8 Q5,-8 5,-2"),
        ["lamb"] = Part("M-11,0 Q-9,-8 4,-5 L8,2 Q1,11 -11,0Z", "M-7,0 Q-3,5 4,2"),
        ["lupine"] = Part("M-7,7 L-9,-15 Q1,-12 7,3 L5,7Z", "M-5,-8 L3,3"),
        ["deer"] = Part("M-9,-6 Q3,-10 8,2 Q0,10 -9,-6Z", "M-5,-4 L4,2"),
        ["moth"] = Part("M4,5 Q2,-4 -7,-12 Q-12,-14 -10,-8 Q-4,-4 0,6Z", "M-8,-11 L-5,-13"),
        ["sealion"] = Part("M-6,5 Q-10,-5 -5,-8 Q2,-10 4,-3 Q7,3 1,7Z", "M-2,-4 L0,1"),
        ["owl"] = Part("M-8,-10 L-3,-7 L-2,-13 L2,-7 L5,-10 L7,5 L-3,5Z", "M-3,-2 L1,1"),
        ["robotdish"] = Part("M-2,7 L-4,-4 L-10,-9 Q-1,-16 7,-10 L0,-4 L2,7Z", "M-6,-8 Q0,-12 3,-9"),
        ["petalears"] = Part("M0,7 Q-12,0 -8,-10 Q1,-12 5,-5 Q10,2 0,7Z", "M-4,-6 Q-4,0 2,4"),
        ["lynx"] = Part("M-7,6 L-8,-7 L-10,-14 L-5,-9 L-4,-13 L-1,-7 L7,4Z", "M-4,-5 L2,3"),
        ["dragonhorns"] = Part("M-5,6 Q-12,-4 -9,-15 Q-4,-18 -2,-11 Q-3,-3 5,5Z", "M-8,-10 L-3,-8 M-7,-5 L-2,-3"),
        ["sharkears"] = Part("M-6,6 Q-10,-6 1,-14 Q2,-4 6,5Z", "M-3,-4 L2,2"),
        ["butterflyears"] = Part("M-2,6 Q-14,0 -11,-11 Q-2,-15 3,-5 Q8,-1 4,6Z", "M-7,-6 Q-2,-5 1,1"),
        ["leafsprout"] = Part("M0,7 Q-11,1 -10,-10 Q0,-13 5,-3 Q7,3 0,7Z", "M-6,-7 L2,3"),
        ["crystale"] = Part("M-5,6 L-9,-7 L-1,-15 L5,-4 L4,6Z", "M-1,-15 L0,4"),
        ["crownpoints"] = Part("M-7,6 L-8,-9 L-2,-3 L2,-12 L6,-2 L6,6Z", "M-6,3 H5"),
        ["carnotaurhorns"] = Part("M-6,7 Q-9,2 -9,-6 Q-9,-12 -13,-16 Q-4,-16 1,-11 Q6,-5 5,5Z", "M-7,-7 Q-3,-6 1,-2 M-6,-2 Q-2,-1 2,2"),
    };

    private static readonly Dictionary<string, PartDrawing> EyesArtwork = new(StringComparer.Ordinal)
    {
        ["teardrops"] = Part("M0,-5 Q5,1 3,4 Q0,6 -3,4 Q-5,1 0,-5Z", "M-1,1 L-1,2"),
        ["keyholes"] = Part("M0,-4 A3,3 0 0 1 2,1 L3,4 H-3 L-2,1 A3,3 0 0 1 0,-4Z", "M-1,-2 H1"),
        ["plus"] = Part("M-1,-4 H1 V-1 H4 V1 H1 V4 H-1 V1 H-4 V-1 H-1Z"),
        ["mooneye"] = Part("M1,-4 C-6,-5 -6,5 1,4 Q-2,1 1,-4Z", "M3,-1 V2"),
        ["daisyeye"] = Part("M0,-3 Q3,-6 4,-2 Q7,1 3,2 Q3,6 0,4 Q-4,6 -4,2 Q-7,0 -4,-2 Q-3,-6 0,-3Z", "M-1,0 H1"),
        ["slit"] = Part("M-4,0 Q0,-7 4,0 Q0,7 -4,0Z", "M0,-3 V3"),
        ["ringeye"] = Part("M-4,0 A4,4 0 1 0 4,0 A4,4 0 1 0 -4,0Z M-2,0 A2,2 0 1 1 2,0 A2,2 0 1 1 -2,0Z"),
        ["checkeriris"] = Part("M-4,-4 H0 V0 H4 V4 H0 V0 H-4Z", "M1,-3 H4 M-4,3 H-1"),
        ["wavyeye"] = Part("M-4,1 Q-2,-4 0,0 T4,-1", "M-4,2 Q-2,-3 0,1 T4,0"),
        ["frosteye"] = Part("M0,-5 V5 M-4,-2 L4,2 M-4,2 L4,-2", "M-2,-4 L0,-2 L2,-4 M-2,4 L0,2 L2,4"),
        ["heartspark"] = Part("M0,4 L-4,0 A2.5,2.5 0 0 1 0,-3 A2.5,2.5 0 0 1 4,0Z", "M-1,-1 H1"),
        ["lightningeye"] = Part("M1,-5 L-3,0 H0 L-1,5 L3,0 H0Z"),
        ["spiralgalaxy"] = Part("M-4,0 A4,4 0 1 1 4,0 A4,4 0 1 1 -4,0Z", "M-2,-1 Q0,-3 2,-1 Q0,2 -1,1"),
        ["catwink"] = Part("M-4,0 Q0,-5 4,0 Q0,3 -4,0Z", "M0,-2 V2"),
        ["diamondiris"] = Part("M0,-5 L4,0 L0,5 L-4,0Z", "M-1,0 H1"),
        ["sleepyline"] = Part("M-4,1 Q0,4 4,1", "M-3,2 H3"),
    };

    private static readonly Dictionary<string, PartDrawing> MouthsArtwork = new(StringComparer.Ordinal)
    {
        ["crooked"] = Part("M-5,1 Q-2,5 1,1 L4,-2"),
        ["bubblegrin"] = Part("M-6,-2 Q0,1 6,-2 Q5,6 0,6 Q-5,6 -6,-2Z", "M-4,1 H4 M0,0 V4"),
        ["chirp"] = Part("M-4,1 L1,-3 L6,1 L1,4Z", "M-3,1 H5"),
        ["squiggle"] = Part("M-6,0 Q-4,-4 -2,0 T2,0 T6,0"),
        ["beanmouth"] = Part("M-4,-2 Q-6,1 -2,4 Q3,6 5,1 Q5,-2 1,0 Q-2,1 -4,-2Z"),
        ["zipper"] = Part("M-6,-1 H6", "M-4,-3 V1 M-1,-3 V1 M2,-3 V1 M5,-1 V3"),
        ["whiskersmile"] = Part("M-7,0 Q-4,5 0,0 Q4,5 7,0", "M0,-2 V0"),
        ["gasp"] = Part("M0,-4 Q4,-5 4,0 Q4,5 0,6 Q-4,5 -4,0 Q-4,-5 0,-4Z", "M-2,3 Q0,1 2,3"),
        ["tinyfang"] = Part("M-5,-1 Q0,3 5,-2", "M2,0 L3,4 L5,-1"),
        ["fishkiss"] = Part("M-3,1 Q-5,-3 -1,-2 Q2,-5 4,-2 Q6,1 2,3 Q-1,5 -3,1Z", "M-2,1 H3"),
        ["foxgrin"] = Part("M-6,0 Q-2,4 2,2 L6,-2", "M3,0 L4,3"),
        ["sharkteeth"] = Part("M-6,-2 H6 Q5,5 0,5 Q-5,5 -6,-2Z", "M-4,-2 L-2,2 L0,-2 L2,2 L4,-2"),
        ["heartlip"] = Part("M-4,0 Q-2,-3 0,-1 Q2,-3 4,0 Q0,4 -4,0Z"),
        ["whistling"] = Part("M-2,0 A2.5,2.5 0 1 0 3,0 A2.5,2.5 0 1 0 -2,0Z"),
        ["bigblep"] = Part("M-5,-1 Q0,2 5,-1", "M-3,1 V5 Q0,8 3,5 V1"),
        ["tinybeak"] = Part("M-3,0 L0,-3 L3,0 L0,3Z", "M-2,0 H2"),
    };

    private static readonly Dictionary<string, PartDrawing> BrowsArtwork = new(StringComparer.Ordinal)
    {
        ["featherbrow"] = Part("M-4,1 Q-1,-4 4,-2 M0,-1 L2,1"),
        ["worrydots"] = Part("M-4,0 H-3 M-1,-1 H0 M2,-2 H3"),
        ["railbrow"] = Part("M-4,-1 H4 M-3,1 H3"),
        ["spikebrow"] = Part("M-4,1 L-1,-3 L1,0 L4,-2"),
        ["curls"] = Part("M-4,1 Q-1,-4 3,-2 Q5,0 2,1"),
        ["asymbrow"] = Part("M-4,1 Q-3,-3 0,-2 M2,-2 L4,0"),
        ["blockbrow"] = Part("M-4,-2 H2 V0 H4 V2 H-4Z"),
        ["swoopbrow"] = Part("M-4,-2 Q0,3 4,-1"),
        ["dashbrow"] = Part("M-4,1 L-2,-1 M0,-2 H2 M3,-1 L4,0"),
        ["stubbybrow"] = Part("M-2,0 H2"),
    };

    private static readonly Dictionary<string, PartDrawing> MarksArtwork = new(StringComparer.Ordinal)
    {
        ["compass"] = Part("M0,-6 L1,-1 L5,0 L1,1 L0,6 L-1,1 L-5,0 L-1,-1Z"),
        ["leafmark"] = Part("M-4,3 Q-6,-3 4,-5 Q6,3 -4,3Z", "M-3,2 L3,-3"),
        ["pawmark"] = Part("M-3,2 Q0,-2 3,2 Q4,5 0,4 Q-4,5 -3,2Z", "M-4,-1 H-3 M-1,-3 H0 M2,-2 H3"),
        ["raindrop"] = Part("M0,-5 Q6,2 3,4 Q0,7 -3,4 Q-6,2 0,-5Z", "M-1,1 L-1,3"),
        ["hourglass"] = Part("M-4,-4 H4 L-3,4 H3Z"),
        ["snowmark"] = Part("M0,-5 V5 M-4,-2 L4,2 M-4,2 L4,-2"),
        ["planetmark"] = Part("M-3,0 A3,3 0 1 0 3,0 A3,3 0 1 0 -3,0Z", "M-6,2 L6,-2"),
        ["musicmark"] = Part("M1,2 V-5 L5,-3 M1,2 A2,2 0 1 1 -3,2 A2,2 0 1 1 1,2Z"),
        ["diamondpair"] = Part("M-3,-3 L-1,0 L-3,3 L-5,0Z M3,-3 L5,0 L3,3 L1,0Z"),
        ["eyedot"] = Part("M-5,0 Q0,-5 5,0 Q0,5 -5,0Z", "M0,-1 V1"),
    };

    private static readonly Dictionary<string, PartDrawing> CheeksArtwork = new(StringComparer.Ordinal)
    {
        ["petalblush"] = Part("M-4,0 Q-4,-4 0,-1 Q3,-4 4,0 Q1,4 -4,0Z"),
        ["boltcheek"] = Part("M-1,-3 H3 L0,0 H3 L-3,4 L-1,1 H-3Z"),
        ["gemcheek"] = Part("M0,-3 L4,0 L0,3 L-4,0Z", "M-2,0 H2"),
        ["patchcheek"] = Part("M-4,-2 H4 V2 H-4Z", "M-2,-2 V2 M2,-2 V2"),
        ["splashcheek"] = Part("M-4,2 L-2,-1 L0,1 L2,-4 L4,2Z"),
        ["cloudcheek"] = Part("M-4,1 Q-6,-1 -3,-2 Q-2,-5 1,-2 Q4,-4 5,0 Q5,3 0,3Z"),
        ["dottedarc"] = Part("M-4,1 H-3 M-1,-1 H0 M2,-2 H3"),
        ["crescentblush"] = Part("M-4,-2 Q0,3 4,-2 Q4,4 0,4 Q-4,4 -4,-2Z"),
        ["waveblush"] = Part("M-4,0 Q-2,-3 0,0 T4,0 M-3,2 Q-1,0 1,2"),
        ["ribbonblush"] = Part("M0,0 L-4,-3 V3Z M0,0 L4,-3 V3Z"),
    };

    private static readonly Dictionary<string, PartDrawing> GlassesArtwork = new(StringComparer.Ordinal)
    {
        ["hexframes"] = Part("M-6,0 L-3,-5 H3 L6,0 L3,5 H-3Z"),
        ["cateye"] = Part("M-7,-5 Q-2,-2 6,-2 Q6,6 0,6 Q-6,6 -7,-5Z"),
        ["speedlens"] = Part("M-7,-2 Q0,-6 7,-3 L5,3 Q-1,6 -6,3Z"),
        ["halfmoon"] = Part("M-6,0 H6 Q5,6 0,6 Q-5,6 -6,0Z"),
        ["squarewire"] = Part("M-5,-5 H5 V5 H-5Z"),
        ["butterlens"] = Part("M-7,-5 Q1,-6 5,0 Q5,6 -1,5 Q-7,4 -7,-5Z"),
        ["tearlens"] = Part("M-5,-4 Q0,-7 5,-4 Q6,1 1,6 Q-5,6 -5,-4Z"),
        ["browline"] = Part("M-6,-4 H6 Q6,5 0,5 Q-6,5 -6,-4Z", "M-6,-3 H6"),
        ["octframes"] = Part("M-3,-6 H3 L6,-3 V3 L3,6 H-3 L-6,3 V-3Z"),
        ["crescentwire"] = Part("M-6,-4 V0 Q-6,6 0,6 Q6,6 6,0 V-4"),
    };

    private static readonly Dictionary<string, PartDrawing> HatsArtwork = new(StringComparer.Ordinal)
    {
        ["trikehorns"] = Part("M-22,8 Q-26,1 -21,-13 Q-17,-9 -15,0 Q-9,-4 -4,0 L0,-9 L4,0 Q9,-4 15,0 Q17,-9 21,-13 Q26,1 22,8 L15,6 Q0,2 -15,6Z", "M-21,-4 L-19,2 M21,-4 L19,2 M0,-5 V1"),
        ["eggshellcap"] = Part("M-20,6 Q-22,-15 0,-20 Q22,-15 20,6 L14,2 L9,8 L3,2 L-4,8 L-9,3 L-15,8Z", "M-10,-11 L-6,-6 L-11,-3 M8,-11 L11,-7"),
        ["paracrest"] = Part("M8,2 Q7,-7 -3,-10 Q-14,-14 -29,-11 Q-27,-6 -21,-4 L-13,-5 Q-4,-3 -5,4Z", "M1,0 Q-5,-8 -22,-8"),
        ["raptorcrest"] = Part("M-11,5 Q-14,-1 -23,-4 Q-19,-8 -10,-5 Q-17,-12 -17,-17 Q-9,-15 -4,-8 L-5,-20 Q3,-15 5,-7 Q11,-12 14,-11 Q11,-3 8,3 Q0,0 -11,5Z", "M-11,1 L-18,-4 M-4,-3 L-13,-12 M2,-4 L-3,-15"),
        ["rainhood"] = Part("M-23,7 Q-20,-21 0,-22 Q20,-21 23,7 L16,9 Q13,-11 0,-11 Q-13,-11 -16,9Z"),
        ["tuliphat"] = Part("M-16,3 L-12,-17 L-3,-11 L0,-22 L6,-12 L15,-16 L17,3Z", "M-11,1 L-7,-8 M8,1 L10,-8"),
        ["fez"] = Part("M-13,2 L-10,-15 H9 L13,2Z", "M2,-15 Q16,-19 16,-5 V0"),
        ["mailcap"] = Part("M-20,1 Q-19,-12 2,-12 Q16,-12 16,-1 L24,3 Q4,9 -20,1Z", "M-6,-9 H3 V-3 H-6Z"),
        ["fortcap"] = Part("M-20,8 V-7 Q-13,-17 0,-15 Q13,-17 20,-7 V8 H13 V-2 H-13 V8Z", "M-14,-7 H14"),
        ["snailhat"] = Part("M-16,2 Q-14,-12 -6,-10 Q-9,-21 3,-19 Q17,-19 15,-5 L21,-3 Q23,3 17,4Z", "M0,-12 Q9,-16 10,-9 Q8,-4 3,-8"),
        ["beehat"] = Part("M-17,3 Q-19,-16 0,-16 Q19,-16 17,3Z", "M-14,-4 H14 M-15,-9 H15 M-7,-15 L-11,-21 M7,-15 L11,-21"),
        ["paperboat"] = Part("M-22,-5 L-11,-5 L0,-17 L11,-5 H22 L13,4 H-13Z", "M-11,-5 H11 M0,-17 V-5"),
        ["citruscap"] = Part("M-19,1 A19,17 0 0 1 19,1Z", "M0,0 L-12,-11 M0,0 V-14 M0,0 L12,-11"),
        ["candlehat"] = Part("M-11,3 H11 L8,-3 H3 V-15 H-3 V-3 H-8Z", "M0,-17 Q-6,-20 0,-25 Q6,-19 0,-17"),
        ["thiefhood"] = Part("M-21,6 Q-22,-18 0,-21 Q22,-18 21,6 L14,4 Q12,-11 0,-12 Q-12,-11 -14,4Z", "M-13,-3 H13"),
        ["crown_mini"] = Part("M-13,2 L-15,-12 L-6,-5 L0,-16 L6,-5 L15,-12 L13,2Z", "M-11,-1 H11 M0,-11 V-6"),
        ["sakurahair"] = Part("M0,-4 Q-9,-14 -14,-5 Q-14,3 -4,1 Q-8,10 0,7 Q8,10 4,1 Q14,3 14,-5 Q9,-14 0,-4Z", "M-2,-2 H2"),
        ["demon_halo"] = Part("M-16,-12 A16,5 0 1 0 16,-12 A16,5 0 1 0 -16,-12Z", "M-12,-15 L-17,-21 M12,-15 L17,-21"),
        ["detective"] = Part("M-23,1 L-17,-5 Q-12,-17 0,-17 Q12,-17 17,-5 L23,1 Q0,6 -23,1Z", "M-15,-4 H15 M0,-17 V-5"),
        ["headphones_cat"] = Part("M-19,4 Q-19,-18 0,-18 Q19,-18 19,4 H14 Q14,-12 0,-12 Q-14,-12 -14,4Z M-14,-11 L-17,-20 L-8,-14Z M14,-11 L17,-20 L8,-14Z"),
        ["mushroom_cap"] = Part("M-23,2 Q-22,-18 0,-19 Q22,-18 23,2 Q0,6 -23,2Z", "M-10,-8 A3,3 0 1 0 -4,-8 A3,3 0 1 0 -10,-8Z M5,-10 A3,3 0 1 0 11,-10 A3,3 0 1 0 5,-10Z"),
        ["sleepcap"] = Part("M-18,3 Q-14,-17 6,-18 Q21,-18 22,-5 L16,-2 Q13,-10 3,-9 Q-9,-8 -14,3Z", "M22,-5 A4,4 0 1 0 22,-4.9Z"),
    };

    private static readonly Dictionary<string, PartDrawing> OutfitsArtwork = new(StringComparer.Ordinal)
    {
        ["raincoat"] = Part("M-20,8 L-17,-5 L-8,-10 L0,-5 L8,-10 L17,-5 L20,8Z", "M0,-5 V8 M-12,2 H-6 M6,2 H12"),
        ["vest"] = Part("M-19,9 L-17,-6 L-7,-8 L0,3 L7,-8 L17,-6 L19,9Z", "M-13,2 H-6 V6 H-13Z M6,2 H13 V6 H6Z"),
        ["poncho"] = Part("M-23,6 L-12,-9 L0,-4 L12,-9 L23,6 L0,12Z", "M-16,4 L0,8 L16,4"),
        ["sash"] = Part("M-18,-9 L-12,-12 L19,6 L14,11Z", "M-10,-7 L13,7"),
        ["puffer"] = Part("M-20,7 L-19,-5 L-10,-10 H10 L19,-5 L20,7Z", "M-17,-3 H17 M-18,2 H18 M0,-9 V7"),
        ["gardenbib"] = Part("M-15,9 L-11,-9 H-7 V-2 H7 V-9 H11 L15,9Z", "M-5,3 H5 V7 H-5Z"),
        ["medal"] = Part("M-12,-9 H-5 L0,-1 L5,-9 H12 L4,3 Q9,9 0,12 Q-9,9 -4,3Z", "M-2,7 H2"),
        ["quilted"] = Part("M-18,7 L-16,-6 L-7,-9 L0,-4 L7,-9 L16,-6 L18,7Z", "M-14,0 L-9,6 L-4,0 L1,6 L6,0 L11,6 L16,0"),
        ["tunic"] = Part("M-21,2 L-16,-7 L-7,-10 L0,-5 L7,-10 L16,-7 L21,2 L13,5 V10 H-13 V5Z", "M-12,3 H12"),
        ["lifesaver"] = Part("M-18,8 L-18,-3 L-10,-9 L-4,-6 L0,1 L4,-6 L10,-9 L18,-3 V8Z", "M-16,1 H-4 M4,1 H16"),
        ["thief_vest"] = Part("M-24,12 L-22,-8 L-8,-10 L0,-1 L8,-10 L22,-8 L24,12Z", "M-16,2 H16 M0,-1 V12 M-10,-4 L-5,1 M10,-4 L5,1"),
        ["cyber_suit"] = Part("M-24,12 L-22,-8 H22 L24,12Z", "M-16,-4 L-8,2 H8 L16,-4 M0,2 V11 M-14,6 H-6 M6,6 H14"),
        ["royal_coat"] = Part("M-24,12 L-22,-9 L-9,-9 L0,-2 L9,-9 L22,-9 L24,12Z", "M-12,-6 V11 M12,-6 V11 M-6,2 H6 M-6,7 H6"),
        ["maid_apron"] = Part("M-24,12 L-22,-8 H22 L24,12Z", "M-10,-8 V10 H10 V-8 M-14,4 Q-10,9 -6,4 Q-2,9 2,4 Q6,9 10,4 Q14,9 18,4"),
        ["chef_coat"] = Part("M-24,12 L-22,-8 H22 L24,12Z", "M-4,-8 V11 M4,-8 V11 M-4,-2 H-3 M4,-2 H5 M-4,4 H-3 M4,4 H5"),
        ["wizard_robe"] = Part("M-24,12 L-22,-9 L-8,-9 L0,0 L8,-9 L22,-9 L24,12Z", "M0,0 V11 M-12,4 L-9,1 L-6,4 L-9,7Z M12,4 L9,1 L6,4 L9,7Z"),
        ["ninja_wrap"] = Part("M-24,12 L-22,-8 H22 L24,12Z", "M-20,-6 L20,10 M20,-6 L-20,10 M-20,3 H20"),
        ["heart_sweater"] = Part("M-24,12 L-22,-8 H22 L24,12Z", "M0,7 L-6,1 A3.5,3.5 0 0 1 0,-3 A3.5,3.5 0 0 1 6,1Z"),
    };

    private static readonly Dictionary<string, PartDrawing> TailsArtwork = new(StringComparer.Ordinal)
    {
        ["rextail"] = Part("M-3,-7 Q12,-7 29,-19 Q27,-6 16,1 Q7,8 -3,8Z", "M6,-4 L10,2 M13,-7 L16,-1 M20,-11 L22,-6"),
        ["longnecktaper"] = Part("M-4,-3 Q17,2 24,-5 Q29,-9 28,-17 Q36,-6 28,1 Q17,10 -4,6Z", "M8,5 Q20,6 27,-1"),
        ["ankyloclub"] = Part("M-3,-3 Q9,-4 18,-10 L18,-15 L23,-18 L28,-17 L31,-13 L31,-8 L27,-4 L22,-3 L18,-6 Q8,3 -3,6Z", "M22,-14 L27,-12 L26,-7 M3,0 L12,-4"),
        ["spinopaddle"] = Part("M-3,-4 Q7,-8 17,-8 Q23,-9 29,-17 Q33,-8 26,-1 Q20,7 7,7 L-3,6Z", "M4,1 Q20,2 28,-10 M11,1 L15,-5 M19,-1 L21,-6"),
        ["raptorfan"] = Part("M-4,-3 Q7,-3 12,-6 Q19,-15 29,-15 L26,-9 L34,-11 Q33,-5 27,-2 L32,0 Q26,7 16,6 Q6,8 -4,6Z", "M5,3 Q16,3 25,-7 M15,1 L23,3 M19,-3 L22,-10 M23,-4 L29,-6"),
        ["leaftrail"] = Part("M0,2 Q8,-6 21,-9 Q19,4 11,6Z", "M5,2 L17,-6"),
        ["raccoon"] = Part("M0,3 Q8,-9 19,-7 Q27,-4 20,3 Q12,9 0,6Z", "M8,-3 L11,5 M14,-6 L17,3"),
        ["seahorse"] = Part("M0,2 Q12,-7 19,-11 Q28,-19 20,-20 Q15,-20 17,-15 Q9,-16 12,-22 Q18,-30 25,-22 Q35,-10 14,-1 L0,6Z"),
        ["beaver"] = Part("M0,2 Q9,-1 14,-8 Q27,-20 29,-10 Q30,-1 17,3 L0,6Z", "M15,-8 L22,0 M20,-12 L27,-5 M13,0 L27,-10"),
        ["rattler"] = Part("M0,4 Q10,-5 17,-7 L19,-11 L22,-12 L24,-16 L28,-13 L27,-9 L24,-7 L22,-3 Q15,3 0,7Z", "M18,-8 L23,-5 M22,-12 L27,-9"),
        ["tasseltail"] = Part("M0,2 Q13,-2 18,-10 L16,-18 L24,-14 L27,-8 L21,-6 Q12,4 0,6Z", "M20,-14 L21,-8 M23,-13 L24,-9"),
        ["pigtail"] = Part("M0,3 Q7,3 10,-5 Q10,-12 18,-13 Q25,-14 26,-9 Q27,-3 20,-3 Q16,-3 16,-6 Q21,-5 21,-9 Q20,-12 16,-9 Q14,4 0,7Z"),
        ["arrowtail"] = Part("M0,1 L16,-6 L13,-11 L28,-9 L21,4 L19,-1 L0,6Z"),
        ["swallowtail"] = Part("M0,1 L25,-17 L20,-4 L29,-1 L18,3 L0,6Z", "M5,2 L20,-4"),
        ["lanterntail"] = Part("M0,3 Q12,2 17,-9 L21,-8 Q15,5 0,7Z M14,-18 H24 L27,-11 L24,-6 H14 L11,-11Z", "M16,-16 V-8 M22,-16 V-8"),
        ["crystal_tail"] = Part("M0,2 L12,-5 L20,-14 L27,-8 L19,2 L8,6Z", "M8,2 L20,-14"),
        ["cloud_tail"] = Part("M0,3 Q6,-5 13,-4 Q18,-11 25,-6 Q31,-2 25,4 Q19,9 11,6 Q5,8 0,6Z"),
        ["lightning_tail"] = Part("M0,2 L12,-5 L9,-10 L26,-16 L17,-5 L21,0 L7,6Z"),
        ["petal_tail"] = Part("M0,3 Q10,-4 19,-11 Q28,-7 22,1 Q14,8 0,6Z", "M6,2 Q15,-4 21,-6"),
        ["cyber_tail"] = Part("M0,2 L10,-2 L14,-9 L26,-11 L24,-5 L15,-4 L11,3 L0,6Z", "M17,-9 H23"),
        ["heart_tail"] = Part("M0,3 Q10,0 16,-8 Q19,-15 24,-12 Q29,-8 22,-2 Q15,3 0,6Z"),
        ["stegotail"] = Part("M-3,-3 Q8,0 14,-5 L14,-12 L19,-8 L22,-16 L24,-10 L29,-14 Q26,-3 17,2 Q9,7 -3,8Z", "M5,4 Q17,3 24,-7"),
    };

    private static readonly Dictionary<string, PartDrawing> BacksArtwork = new(StringComparer.Ordinal)
    {
        ["raptorfeathers"] = Part("M-4,3 Q3,-11 20,-13 L18,-7 L25,-9 L21,-1 L27,-1 Q23,6 14,9 L17,11 Q9,16 1,11Z", "M3,8 L19,-8 M8,7 L20,2 M10,5 L12,-6"),
        ["mothwings"] = Part("M-3,3 Q4,-22 25,-21 Q34,-8 21,0 Q26,15 11,17Z", "M5,0 Q14,-15 25,-16 M11,1 Q18,3 19,9"),
        ["dandelion"] = Part("M-3,3 Q7,-11 17,-21 Q22,-23 24,-19 L19,-11 L29,-13 L31,-8 L22,-3 L31,0 L28,5 L19,4 L22,12 L17,15 L6,8Z", "M4,3 L20,-13 M6,5 L24,0"),
        ["glider"] = Part("M-6,5 L5,-15 H31 L21,-4 L15,-3 L7,10Z", "M4,1 L24,-11"),
        ["fernback"] = Part("M-2,6 Q3,-13 25,-19 L24,-13 L17,-10 L23,-10 L19,-4 L12,-4 L18,0 L14,5 L8,3 L11,9 L3,12Z", "M2,8 Q7,-7 20,-15"),
        ["gearback"] = Part("M2,-7 L7,-8 L9,-15 H16 L18,-9 L24,-9 L27,-4 L24,1 L28,5 L24,11 L18,10 L15,15 H8 L6,9 L0,8 L-2,2Z", "M8,0 A5,5 0 1 1 18,0 A5,5 0 1 1 8,0Z"),
        ["scrollpack"] = Part("M2,-15 H19 Q24,-14 24,-9 V9 L27,11 Q27,17 20,17 H0 Q5,13 5,8 V-9Z", "M7,-7 H21 M7,8 H24"),
        ["sailback"] = Part("M-2,7 L6,-17 Q18,-19 25,-11 L20,6Z", "M6,-17 L11,8 M20,6 L26,10"),
        ["kiteback"] = Part("M-3,5 L12,-19 L29,-6 L18,13Z", "M12,-19 L18,13 M-3,5 L29,-6"),
        ["parachute"] = Part("M-8,-6 Q9,-24 31,-8 L27,-4 Q12,-9 -5,-2Z", "M-4,-3 L6,12 M25,-4 L6,12"),
        ["scallopback"] = Part("M-1,6 Q-3,-7 5,-10 Q7,-18 15,-14 Q22,-18 26,-11 Q34,-7 27,2 Q19,13 2,13Z", "M3,10 L9,-8 M3,10 L18,-10 M3,10 L25,-4"),
        ["bat_cape"] = Part("M-2,-8 Q14,-14 28,-4 L23,14 L15,8 L7,15 L-2,9Z", "M6,-6 L15,8 M14,-8 L23,14"),
        ["sakura_wings"] = Part("M-2,2 Q6,-20 26,-18 Q30,-4 17,2 Q22,12 9,14Z", "M6,0 Q15,-12 22,-13 M8,3 L15,8"),
        ["crystal_wings"] = Part("M-2,4 L9,-20 L26,-13 L18,0 L25,10 L8,14Z", "M9,-20 L12,6 M26,-13 L10,4"),
        ["rocket_pack"] = Part("M2,-13 H14 Q19,-13 19,-6 V10 H2Z M6,10 L3,19 L10,15 L15,19 L13,10Z", "M6,-8 H14 M6,-2 H14"),
        ["halo_rings"] = Part("M2,-14 A14,14 0 1 1 2,14 A14,14 0 1 1 2,-14Z", "M6,-8 A8,8 0 1 1 6,8 A8,8 0 1 1 6,-8Z"),
        ["thief_bag"] = Part("M3,-12 L10,-16 L16,-11 Q25,-6 24,6 Q22,16 11,16 Q2,15 1,5 Q1,-5 3,-12Z", "M6,-10 H16 M9,2 H15"),
    };

    private static readonly Dictionary<string, PartDrawing> TopBacksArtwork = new(StringComparer.Ordinal)
    {
        ["stegoplates"] = Part("M-24,17 L-27,5 L-22,-3 L-14,4 L-16,-7 L-9,-16 L0,-9 L4,-17 L11,-22 L18,-15 L20,-2 L25,-7 L29,-2 L26,16Z", "M-20,11 L-22,1 M-7,7 L-9,-11 M10,4 L11,-17 M23,9 L26,-2"),
        ["ankyloscutes"] = Part("M-32,19 L-35,10 L-28,9 L-30,1 L-23,3 L-21,-7 L-15,-3 L-10,-11 L-3,-6 L3,-12 L10,-6 L16,-9 L20,-3 L27,-4 L27,3 L34,5 L30,12 L32,18 L22,23 H-22Z", "M-20,-3 L-14,0 L-14,6 L-21,8 L-25,3Z M-6,-6 L1,-9 L7,-5 L6,0 L-1,3 L-7,-1Z M13,-5 L20,-1 L19,5 L12,6 L9,1Z"),
        ["spinosail"] = Part("M-27,28 Q-34,16 -31,4 Q-29,-4 -27,-14 Q-22,-19 -19,-22 Q-12,-28 -7,-25 L0,-18 L8,-10 L19,4 L22,15 L13,24Z", "M-24,18 L-26,-11 M-18,12 L-19,-19 M-12,9 L-10,-23 M-5,8 L-2,-18 M3,9 L6,-10"),
    };

    private static readonly Dictionary<string, PartDrawing> PropsArtwork = new(StringComparer.Ordinal)
    {
        ["amber_prop"] = Part("M-10,-3 L-4,-10 L5,-10 L11,-3 L9,6 L3,10 L-6,8 L-11,3Z", "M-10,-3 L-4,0 L-4,-10 M-4,0 L3,-4 L5,-10 M3,-4 L11,-3 M-4,0 L-2,5 L3,10 M1,1 L5,4 M2,2 L1,5 M4,3 L7,2"),
        ["fossil_prop"] = Part("M-10,-4 L-5,-10 L5,-9 L11,-3 L10,5 L4,10 L-6,9 L-11,3Z", "M5,5 Q-4,10 -7,3 Q-10,-4 -2,-6 Q5,-8 6,-1 Q6,4 1,4 Q-4,4 -4,0 Q-3,-3 1,-2 Q3,-1 1,1"),
        ["fern_prop"] = Part("M-7,10 L-2,1 Q-7,-1 -10,-5 Q-4,-6 0,-3 Q-4,-7 -3,-11 Q1,-11 3,-7 L8,-12 Q10,-7 6,-3 Q11,-5 13,-2 Q10,3 4,3 L0,8 L-4,12Z", "M-4,8 Q1,-1 8,-8 M0,1 L-5,-3 M4,-3 L9,-2"),
        ["teapot"] = Part("M-9,-2 L-14,-7 L-8,-6 Q-4,-11 3,-8 Q13,-11 13,-3 Q12,1 8,1 Q6,8 -3,8 Q-9,7 -9,-2Z", "M8,-5 Q14,-8 10,-2 M-5,-9 H3"),
        ["donut"] = Part("M-10,0 A10,9 0 1 0 10,0 A10,9 0 1 0 -10,0Z M-3,0 A3,3 0 1 1 3,0 A3,3 0 1 1 -3,0Z", "M-6,-5 L-4,-4 M4,4 L6,3 M5,-5 V-3"),
        ["hourglassprop"] = Part("M-7,-9 H7 L2,0 L7,9 H-7 L-2,0Z", "M-4,-6 H4 M-3,6 L0,3 L3,6"),
        ["wateringcan"] = Part("M-7,-5 H5 L7,6 H-9Z M-8,-1 L-13,-8 L-16,-6 L-9,4Z M5,-3 Q15,-5 12,2 Q10,6 7,5Z", "M-5,2 H4"),
        ["paintbrush"] = Part("M-6,10 L-8,8 L0,-3 Q-2,-8 7,-12 Q9,-4 3,-1Z", "M0,-3 L3,-1 M4,-3 L7,-9"),
        ["telescope"] = Part("M-11,5 L-13,1 L6,-9 L10,-5 L2,0 L3,9 H0 L-1,2Z", "M-7,-1 L-5,2 M5,-8 L8,-5"),
        ["paperfan"] = Part("M-1,9 L-13,-5 Q0,-16 13,-5 L1,9Z", "M0,6 L-8,-6 M0,6 L0,-9 M0,6 L8,-6"),
        ["keyprop"] = Part("M-11,-4 A5,5 0 1 1 -1,-4 L11,5 L9,9 L6,7 L7,5 L4,3 L3,5 L0,3 L-3,0 A5,5 0 0 1 -11,-4Z M-8,-4 A2,2 0 1 0 -4,-4 A2,2 0 1 0 -8,-4Z"),
        ["cassette"] = Part("M-12,-7 H12 V7 H-12Z", "M-8,-4 H8 V2 H-8Z M-7,6 L-4,3 H4 L7,6 M-5,-2 H-3 M3,-2 H5"),
        ["pie"] = Part("M-9,7 L-4,-9 Q8,-9 11,0 L10,4Z", "M-4,-9 L-4,-6 Q5,-6 8,0 L-9,7"),
        ["boba_prop"] = Part("M-7,-6 H7 L5,9 H-5Z M-2,-6 V-12 H2 V-6Z", "M-3,4 A1,1 0 1 0 -1,4 M2,5 A1,1 0 1 0 4,5 M0,1 A1,1 0 1 0 2,1"),
        ["dagger_prop"] = Part("M-9,9 L-5,5 L-8,2 L-5,-1 L-2,2 L9,-9 L11,-7 L0,4 L3,7 L0,10 L-3,7 L-7,11Z"),
        ["rose_prop"] = Part("M0,10 V-2 M0,-2 Q-6,-7 0,-11 Q6,-7 0,-2Z M0,3 Q-6,1 -5,6 Q-1,7 0,3Z", "M-2,-7 Q0,-5 2,-7"),
        ["katana_prop"] = Part("M-10,10 L-6,6 L-9,3 L-7,1 L-4,4 L10,-10 L12,-8 L-2,6 L1,9 L-1,11 L-4,8 L-8,12Z"),
        ["gamepad_prop"] = Part("M-10,-4 H10 Q14,-4 13,4 Q12,9 7,6 L4,3 H-4 L-7,6 Q-12,9 -13,4 Q-14,-4 -10,-4Z", "M-8,0 H-4 M-6,-2 V2 M6,-1 H7 M8,1 H9"),
        ["potion_prop"] = Part("M-3,-10 H3 V-5 L9,4 Q10,9 5,9 H-5 Q-10,9 -9,4 L-3,-5Z", "M-6,3 H6 M-3,-7 H3"),
        ["lantern_prop"] = Part("M-6,-7 H6 L9,0 L6,8 H-6 L-9,0Z M-4,-10 H4 V-7 H-4Z", "M-3,-6 V7 M3,-6 V7 M0,-6 V7"),
        ["crystal_prop"] = Part("M0,-11 L7,-2 L4,10 H-4 L-7,-2Z", "M0,-11 V10 M-7,-2 H7"),
    };

    private static readonly Dictionary<string, PartDrawing> GesturesArtwork = new(StringComparer.Ordinal)
    {
        ["highfive"] = Part("M-5,7 L-7,0 Q-9,-4 -6,-4 L-3,-1 L-4,-9 Q-3,-11 -2,-9 L0,-3 L0,-11 Q1,-13 3,-11 L3,-3 L5,-9 Q7,-11 8,-8 L6,0 L9,-4 Q11,-4 10,-1 L6,7Z", "M-3,2 Q1,-1 5,2"),
        ["pinkypromise"] = Part("M-5,5 Q-9,-2 -5,-3 L3,-3 L3,-9 Q4,-13 7,-10 V1 Q8,7 2,8 H-3Z", "M-4,1 H2"),
        ["tiphat"] = Part("M-7,3 L-2,-1 L2,-7 Q5,-8 5,-5 L3,-1 L9,-4 Q12,-3 10,-1 L3,5 L-3,8Z", "M-2,1 L2,2"),
        ["hush"] = Part("M-5,5 V-2 Q-4,-5 -1,-3 V-12 Q1,-15 3,-12 V-4 Q7,-4 7,1 Q7,8 2,8 H-3Z", "M0,0 H5"),
        ["thumbdown"] = Part("M-6,-4 H6 Q9,-2 7,3 H2 L1,9 Q-1,12 -3,8 V4 H-6Z", "M-3,-2 V3"),
        ["pinch"] = Part("M-6,4 L-5,-2 L1,-5 Q7,-5 8,-1 Q7,1 4,-1 Q1,-2 1,1 Q2,4 5,2 Q8,1 7,4 Q4,8 0,6 L-3,8Z", "M-2,1 L0,2"),
        ["fanfingers"] = Part("M-5,5 L-7,0 L-10,-4 Q-11,-7 -8,-6 L-3,-2 L-5,-10 Q-4,-13 -2,-10 L1,-3 L3,-10 Q5,-12 6,-9 L4,-2 L9,-6 Q12,-6 10,-3 L5,5Z"),
        ["scoop"] = Part("M-7,1 L-3,0 Q1,3 4,0 L8,-3 Q11,-2 9,1 Q7,7 2,7 H-6Z", "M-3,3 Q1,5 4,2"),
        ["countthree"] = Part("M-5,6 L-7,0 L-5,-4 L-3,-1 L-3,-9 Q-2,-11 0,-9 V-3 L2,-12 Q4,-13 5,-10 L3,-2 L6,-8 Q8,-9 9,-6 L6,1 L5,6Z"),
        ["knock"] = Part("M-6,0 L-3,-5 H4 Q7,-4 8,1 L6,6 H-5Z", "M-4,0 H4 M-1,-4 V0 M3,-4 V0 M9,-5 L12,-8 M10,0 H14"),
    };

    private static readonly Dictionary<string, PartDrawing> PatternsArtwork = new(StringComparer.Ordinal)
    {
        ["diamonds"] = Part("M0,-5 L4,0 L0,5 L-4,0Z", "M-6,-6 L6,6 M6,-6 L-6,6"),
        ["fishscale"] = Part("M-6,0 Q0,8 6,0 M-6,-6 Q0,2 6,-6"),
        ["mountains"] = Part("M-7,4 L-2,-4 L1,0 L4,-5 L7,4Z"),
        ["daisyprint"] = Part("M0,-2 Q-6,-7 -5,-1 Q-8,3 -2,2 Q0,8 2,2 Q8,3 5,-1 Q6,-7 0,-2Z", "M-1,0 H1"),
        ["honeycomb"] = Part("M-5,-3 L0,-6 L5,-3 V3 L0,6 L-5,3Z"),
        ["sprinkles"] = Part("M-5,-4 L-2,-2 M2,-5 L3,-2 M-6,2 L-4,4 M0,1 L2,3 M5,0 L6,3"),
        ["raindrops"] = Part("M0,-5 Q7,3 0,5 Q-7,3 0,-5Z", "M-1,2 L0,3"),
        ["wavegrid"] = Part("M-6,-3 Q-3,-7 0,-3 T6,-3 M-6,3 Q-3,-1 0,3 T6,3"),
        ["crosshatch"] = Part("M-5,-2 L2,5 M-2,-5 L5,2 M-5,2 L2,-5 M-2,5 L5,-2"),
        ["terrazzo"] = Part("M-5,-4 L-1,-5 L0,-1 L-5,0Z M2,-1 L6,0 L5,4 L1,5Z"),
        ["heartprint"] = Part("M0,4 L-4,0 A2.2,2.2 0 0 1 0,-3 A2.2,2.2 0 0 1 4,0Z"),
        ["starprint"] = Part("M0,-5 L1.5,-1.5 L5,0 L1.5,1.5 L0,5 L-1.5,1.5 L-5,0 L-1.5,-1.5Z"),
        ["boltprint"] = Part("M1,-5 L-3,0 H0 L-1,5 L3,0 H0Z"),
        ["sakuraprint"] = Part("M0,-4 Q4,-4 3,0 Q0,4 -3,0 Q-4,-4 0,-4Z", "M0,-2 V1"),
        ["circuitprint"] = Part("M-6,-3 H-1 V3 H6 M-3,3 H-1 M2,-3 H6"),
        ["camoprint"] = Part("M-6,-2 Q-3,-6 1,-3 Q5,-5 6,0 Q3,4 -2,3 Q-6,4 -6,-2Z"),
    };

    private static readonly Dictionary<string, PartDrawing> AurasArtwork = new(StringComparer.Ordinal)
    {
        ["raincloud"] = Part("M-2,-5 Q4,1 1,3 Q-2,6 -4,2 Q-5,0 -2,-5Z", "M3,2 L2,5"),
        ["trefoil"] = Part("M0,0 Q-6,3 -5,-2 Q-4,-5 0,-2 Q4,-5 5,-2 Q6,3 0,0 Q4,6 0,6 Q-4,6 0,0Z"),
        ["comets"] = Part("M-6,3 L0,-1 L3,-5 L5,-2 L3,1Z", "M-7,0 L-2,-4"),
        ["bats"] = Part("M-6,-3 Q-2,-5 0,-1 Q2,-5 6,-3 L4,3 L0,2 L-4,3Z"),
        ["candles"] = Part("M-2,-1 H2 V5 H-2Z", "M0,-6 Q-4,-3 0,-2 Q4,-3 0,-6"),
        ["kites"] = Part("M0,-5 L4,-1 L0,3 L-4,-1Z", "M0,3 Q3,6 -1,7"),
        ["autumn"] = Part("M-5,2 L-3,-2 L-1,-1 L0,-5 L2,-2 L5,-2 L4,2 L0,4Z", "M-2,5 L2,0"),
        ["orbits"] = Part("M-4,0 A4,4 0 1 0 4,0 A4,4 0 1 0 -4,0Z", "M-6,1 L6,-1"),
        ["bloom"] = Part("M0,-2 Q-4,-7 -5,-1 Q-8,3 -2,2 Q0,7 2,2 Q8,3 5,-1 Q4,-7 0,-2Z"),
        ["fizz"] = Part("M-5,-2 A2,2 0 1 0 -1,-2 A2,2 0 1 0 -5,-2Z M0,3 A3,3 0 1 0 6,3 A3,3 0 1 0 0,3Z"),
    };

    // Each drawing uses local coordinates centered on its attachment point.
    private static bool DrawPart(DrawingContext dc, Dictionary<string, PartDrawing> catalog, string id,
        double x, double y, Brush? fill, Pen outline, Pen? detail = null, double scaleX = 1, double scaleY = 1)
    {
        if (!catalog.TryGetValue(id, out var art)) return false;

        dc.PushTransform(new TranslateTransform(x, y));
        dc.PushTransform(new ScaleTransform(scaleX, scaleY));
        dc.DrawGeometry(fill, outline, art.Shape);
        if (art.Detail is { } decoration)
            dc.DrawGeometry(null, detail ?? outline, decoration);
        dc.Pop();
        dc.Pop();
        return true;
    }

    private static bool DrawPairedPart(DrawingContext dc, Dictionary<string, PartDrawing> catalog, string id,
        double x, double y, double spacing, Brush? fill, Pen outline, Pen? detail = null, double scaleY = 1)
    {
        if (!DrawPart(dc, catalog, id, x - spacing, y, fill, outline, detail, scaleY: scaleY)) return false;
        DrawPart(dc, catalog, id, x + spacing, y, fill, outline, detail, -1, scaleY);
        return true;
    }

    private static (Geometry Geo, double Width, double Height, double Top, double FaceY)? BuildNewBody(
        string id, double bottom, double breath)
    {
        if (!BodiesArtwork.TryGetValue(id, out var art)) return null;

        Rect bounds = art.Shape.Bounds;
        double scaleY = 1 + breath / 55;
        double height = bounds.Height * scaleY;
        var geometry = art.Shape.Clone();
        geometry.Transform = new MatrixTransform(1, 0, 0, scaleY, -bounds.X - bounds.Width / 2,
            bottom - bounds.Bottom * scaleY);
        geometry.Freeze();
        double faceHeight = id switch
        {
            "brachiosaurus" => .83,
            "trex" or "spinosaurus" or "parasaurolophus" or "carnotaurus" or "velociraptor" => .67,
            "ankylosaurus" => .40,
            _ => .49
        };
        return (geometry, bounds.Width, height, bottom - height, bottom - height * faceHeight);
    }

    private static readonly IReadOnlyDictionary<string, (Color Color, double Width, DashStyle? Dash)> OutlineStyles =
        new Dictionary<string, (Color, double, DashStyle?)>(StringComparer.Ordinal)
        {
            ["copper"] = (Colors.Peru, 2.3, null),
            ["aquaedge"] = (Colors.MediumTurquoise, 1.8, null),
            ["orchidedge"] = (Colors.Orchid, 2.0, null),
            ["emberedge"] = (Colors.Tomato, 2.4, null),
            ["frostedge"] = (Colors.LightSkyBlue, 2.6, null),
            ["mintedge"] = (Colors.MediumAquamarine, 1.6, null),
            ["pencil"] = (Colors.DimGray, .85, null),
            ["stipple"] = (Colors.SlateBlue, 1.75, DashStyles.Dot),
            ["dashrim"] = (Colors.SteelBlue, 1.45, DashStyles.Dash),
            ["chalk"] = (Colors.FloralWhite, 2.8, DashStyles.DashDot),
        };

    private static Pen? NewOutline(string id)
    {
        if (!OutlineStyles.TryGetValue(id, out var style)) return null;
        if (style.Dash is null) return FrozenPen(style.Color, style.Width);
        var pen = FrozenPen(style.Color, style.Width).Clone();
        pen.DashStyle = style.Dash;
        pen.Freeze();
        return pen;
    }

    private static (double Cadence, double Lift, double Tilt) GetStudioMotion(string vibe) => vibe switch
    {
        "tiptoe" => (1.35, .75, .6),
        "stroll" => (.82, .45, 1.4),
        "waggle" => (1.25, .35, 4.7),
        "pogo" => (1.55, 3.8, .5),
        "shuffle" => (1.80, .25, 1.4),
        "sway" => (.62, .35, 5.2),
        "drift" => (.48, 2.7, 2.6),
        "jitter" => (2.60, .65, 2.4),
        "march" => (1.05, 1.9, .75),
        "glide" => (.75, 1.7, .4),
        _ => (1, 0, 0)
    };
}
