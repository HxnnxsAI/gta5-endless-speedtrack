// =====================================================================
//  EndlessSpeedTrack  –  endlose Geschwindigkeits-Teststrecke für GTA V
//  Benötigt: ScriptHookV + ScriptHookVDotNet 3 (SHVDN v3)
//  Installation: Diese Datei in den Ordner "GTA V\scripts" legen.
//
//  Tasten (im Spiel, unten änderbar):
//    F5  Strecke bauen und dich (mit Auto) an den Start setzen.
//        Die Strecke geht 13 km quer über die Karte (Süd -> Nord, 1000 m hoch).
//        Kurz vor dem Nordende wirst du zurück an den Anfang versetzt,
//        Tempo, Richtung und Motor bleiben erhalten.
//    F6  Strecke entfernen
//    L   Spurhalte-Modus an/aus: Auto bleibt mittig und geradeaus
//    U   Einheiten umschalten: km/h + km  <->  mph + Meilen
//    F7  Menyoo-Datei schreiben: menyooStuff\Spooner\EndlessSpeedTrack.xml
//        (gerade Strecke mit festen Wänden, zum Laden über Menyoo Spooner)
//
//  Die Maße der Bauteile werden im Spiel gemessen, darum passen Boden
//  und Wände immer lückenlos zusammen, egal welches Modell du einträgst.
// =====================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;

public class EndlessSpeedTrack : Script
{
    // ----------------------------- Einstellungen -----------------------------
    const Keys KeyBuild = Keys.F5;
    const Keys KeyRemove = Keys.F6;
    const Keys KeyExport = Keys.F7;
    const Keys KeyLane = Keys.L;       // Spurhalte-Modus an/aus (L, weil F8-F11 oft von anderen Mods belegt sind)
    const Keys KeyUnits = Keys.U;      // Einheiten umschalten: km/h + km  <->  mph + Meilen
    const bool StartImperial = false;  // true = beim Start mph/Meilen anzeigen

    // Spurhalte-Modus
    const float LanePullStrength = 3f; // wie stark zur Mitte gezogen wird
    const float LanePullMax = 8f;      // maximal so schnell seitlich (m/s)

    // Boden- und Wandmodelle (Stunt-DLC, im Spiel enthalten).
    // Mehrere Namen = Ersatz, falls das erste Modell nicht geladen werden kann.
    static readonly string[] FloorModels = { "stt_prop_track_straight_l", "stt_prop_stunt_track_straight" };
    static readonly string[] WallModels = { "stt_prop_track_straight_bar_l", "stt_prop_stunt_bblock_huge_01" };

    const int LoopWallLayers = 2;      // Wände übereinander (F5-Strecke), höher = sicherer
    const int ExportWallLayers = 1;    // Wände übereinander (Menyoo-Datei), weniger Objekte
    const float WallInset = 0.3f;      // Wand ragt so viele Meter auf den Boden (keine Lücke)
    const float Overlap = 0.05f;       // Bodenteile überlappen leicht (keine Kante)

    // Lage: quer über die ganze Karte, vom Meer im Süden (unter Los Santos)
    // bis zum Meer im Norden (über Paleto Bay). Strecke läuft nach Norden (+Y).
    const float TrackX = 0f;
    const float TrackZ = 1000f;        // Höhe der Fahrbahn (Mount Chiliad ist ca. 800 m hoch)
    const float TrackStartY = -4500f;  // Süden (ein Stück übers Meer hinaus)
    const float TrackEndY = 8500f;     // Norden (ein Stück übers Meer hinaus) -> 13 km

    // Endlos-Modus (F5)
    const float LoopMargin = 800f;     // so weit vor jedem Ende wird versetzt
    const int MaxProps = 1800;         // wird es mehr, gibt es nur eine Wandreihe

    // Tempo-Grenze des Spiels für dein Auto anheben (Meter pro Sekunde, 10000 = 36000 km/h)
    const float MaxSpeed = 10000f;
    // -------------------------------------------------------------------------

    class Part
    {
        public Model Model;
        public string Name;
        public float AlongMin, AlongMax, LatMin, LatMax, MinZ, MaxZ;
        public float Yaw;
        public float Along { get { return AlongMax - AlongMin; } }
        public float Lat { get { return LatMax - LatMin; } }
        public float Height { get { return MaxZ - MinZ; } }
    }

    struct Placement
    {
        public Part Part;
        public Vector3 Pos;
    }

    readonly List<Prop> spawned = new List<Prop>();
    bool loopActive;
    bool laneAssist;
    bool imperial = StartImperial;

    // --------------------------------------------------------------- Einheiten
    string FormatSpeed(float kmh)
    {
        return imperial
            ? string.Format(CultureInfo.InvariantCulture, "{0:0} mph", kmh / 1.609344f)
            : string.Format(CultureInfo.InvariantCulture, "{0:0} km/h", kmh);
    }

    string FormatDistance(float meters)
    {
        return imperial
            ? string.Format(CultureInfo.InvariantCulture, "{0:0.00} mi", meters / 1609.344f)
            : string.Format(CultureInfo.InvariantCulture, "{0:0.00} km", meters / 1000f);
    }
    float loopStartY, loopEndY, loopShift;
    float topSpeed;
    double distance;
    Vector3 lastPos;

    public EndlessSpeedTrack()
    {
        Interval = 0;
        Tick += OnTick;
        KeyDown += OnKeyDown;
        Aborted += (s, e) => RemoveTrack();
    }

    // ---------------------------------------------------------------- Messen
    static Part LoadPart(string[] names)
    {
        foreach (string name in names)
        {
            var model = new Model(name);
            if (!model.IsInCdImage) continue;
            if (!model.Request(5000)) continue;

            var outMin = new OutputArgument();
            var outMax = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, outMin, outMax);
            Vector3 min = outMin.GetResult<Vector3>();
            Vector3 max = outMax.GetResult<Vector3>();

            var p = new Part { Model = model, Name = name, MinZ = min.Z, MaxZ = max.Z };
            if ((max.Y - min.Y) >= (max.X - min.X))
            {
                // lange Seite = lokale Y-Achse, keine Drehung nötig
                p.Yaw = 0f;
                p.AlongMin = min.Y; p.AlongMax = max.Y;
                p.LatMin = min.X; p.LatMax = max.X;
            }
            else
            {
                // lange Seite = lokale X-Achse, 90° drehen: lokal X -> Welt Y, lokal Y -> Welt -X
                p.Yaw = 90f;
                p.AlongMin = min.X; p.AlongMax = max.X;
                p.LatMin = -max.Y; p.LatMax = -min.Y;
            }
            return p;
        }
        return null;
    }

    // ------------------------------------------------------------ Anordnung
    static List<Placement> Layout(Part floor, Part wall, float startY, float length, int wallLayers)
    {
        var list = new List<Placement>();
        float halfWidth = floor.Lat / 2f;
        float latCenter = (floor.LatMin + floor.LatMax) / 2f;

        float floorStep = floor.Along - Overlap;
        int floorCount = (int)Math.Ceiling(length / floorStep);
        for (int i = 0; i < floorCount; i++)
        {
            float y = startY + i * floorStep - floor.AlongMin;
            list.Add(new Placement { Part = floor, Pos = new Vector3(TrackX - latCenter, y, TrackZ - floor.MaxZ) });
        }

        float wallStep = wall.Along - Overlap;
        int wallCount = (int)Math.Ceiling(length / wallStep);
        float leftX = (TrackX - halfWidth + WallInset) - wall.LatMax;   // Innenseite links an Bodenkante
        float rightX = (TrackX + halfWidth - WallInset) - wall.LatMin;  // Innenseite rechts an Bodenkante
        for (int layer = 0; layer < wallLayers; layer++)
        {
            float z = TrackZ - 0.1f - wall.MinZ + layer * (wall.Height - 0.05f);
            for (int i = 0; i < wallCount; i++)
            {
                float y = startY + i * wallStep - wall.AlongMin;
                list.Add(new Placement { Part = wall, Pos = new Vector3(leftX, y, z) });
                list.Add(new Placement { Part = wall, Pos = new Vector3(rightX, y, z) });
            }
        }
        return list;
    }

    bool LoadParts(out Part floor, out Part wall)
    {
        floor = LoadPart(FloorModels);
        wall = LoadPart(WallModels);
        if (floor == null || wall == null)
        {
            GTA.UI.Notification.Show("~r~Speedtrack:~s~ Could not load the track models.");
            return false;
        }
        return true;
    }

    // ---------------------------------------------------------------- Bauen
    void BuildTrack()
    {
        RemoveTrack();
        Part floor, wall;
        if (!LoadParts(out floor, out wall)) return;

        float startY = TrackStartY;
        float length = TrackEndY - TrackStartY;
        int layers = LoopWallLayers;
        var layout = Layout(floor, wall, startY, length, layers);
        while (layout.Count > MaxProps && layers > 1)
        {
            layers--;
            layout = Layout(floor, wall, startY, length, layers);
        }

        GTA.UI.Screen.FadeOut(300);
        Wait(300);
        int n = 0;
        foreach (var pl in layout)
        {
            Prop prop = World.CreateProp(pl.Part.Model, pl.Pos, new Vector3(0f, 0f, pl.Part.Yaw), false, false);
            if (prop == null) continue;
            Function.Call(Hash.FREEZE_ENTITY_POSITION, prop.Handle, true);
            Function.Call(Hash.SET_ENTITY_LOD_DIST, prop.Handle, 16000);
            spawned.Add(prop);
            if (++n % 25 == 0) Yield();
        }

        float floorStep = floor.Along - Overlap;
        float wallStep = wall.Along - Overlap;
        // Versatz muss ein Vielfaches beider Teillängen sein, damit es nahtlos aussieht
        loopStartY = startY + LoopMargin;
        loopEndY = startY + length - LoopMargin;
        float wanted = loopEndY - loopStartY;
        loopShift = CommonShift(floorStep, wallStep, wanted);
        loopActive = true;

        Entity ent = PlayerEntity();
        ent.Position = new Vector3(TrackX, loopStartY + 50f, TrackZ + 1.5f);
        ent.Heading = 0f;
        ent.Velocity = Vector3.Zero;
        topSpeed = 0f; distance = 0; lastPos = ent.Position;

        Wait(500);
        GTA.UI.Screen.FadeIn(500);
        GTA.UI.Notification.Show(string.Format(CultureInfo.InvariantCulture,
            "~g~Speedtrack built~s~ ({0} parts)~n~Length: {1}~n~L: lane assist   U: units   F6: remove",
            spawned.Count, FormatDistance(length)));
    }

    // größter Versatz <= wanted, der zu beiden Rastern passt (sonst Bodenraster)
    static float CommonShift(float a, float b, float wanted)
    {
        float best = (float)Math.Floor(wanted / a) * a;
        for (int i = (int)Math.Floor(wanted / a); i > 0; i--)
        {
            float s = i * a;
            float r = s % b;
            if (r < 0.02f || b - r < 0.02f) return s;
        }
        return best;
    }

    void RemoveTrack()
    {
        loopActive = false;
        foreach (var p in spawned)
            if (p != null && p.Exists()) p.Delete();
        spawned.Clear();
    }

    Entity PlayerEntity()
    {
        Ped ped = Game.Player.Character;
        Vehicle veh = ped.CurrentVehicle;
        return veh != null && veh.Exists() ? (Entity)veh : ped;
    }

    // --------------------------------------------------------------- Endlos
    void OnTick(object sender, EventArgs e)
    {
        if (!loopActive) return;
        Entity ent = PlayerEntity();
        Vector3 pos = ent.Position;

        // nur wenn man auf der Strecke ist
        if (Math.Abs(pos.X - TrackX) < 200f && pos.Z > TrackZ - 50f)
        {
            if (ent is Vehicle)
                Function.Call(Hash.SET_ENTITY_MAX_SPEED, ent.Handle, MaxSpeed);

            // Spurhalte-Modus: Auto bleibt in der Mitte und zeigt genau geradeaus
            if (laneAssist && ent is Vehicle)
            {
                Vector3 vel = ent.Velocity;
                float dx = TrackX - pos.X;
                float pull = Math.Max(-LanePullMax, Math.Min(LanePullMax, dx * LanePullStrength));
                ent.Velocity = new Vector3(pull, vel.Y, vel.Z);

                float h = ent.Heading;
                bool north = h < 90f || h > 270f;
                Vector3 r = ent.Rotation;
                ent.Rotation = new Vector3(r.X, 0f, north ? 0f : 180f);
                Function.Call(Hash.SET_ENTITY_ANGULAR_VELOCITY, ent.Handle, 0f, 0f, 0f);
            }

            float dy = 0f;
            if (pos.Y > loopEndY) dy = -loopShift;
            else if (pos.Y < loopStartY) dy = loopShift;

            if (dy != 0f)
            {
                Vector3 vel = ent.Velocity;
                Vector3 rot = ent.Rotation;
                Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, ent.Handle, pos.X, pos.Y + dy, pos.Z, false, false, false);
                ent.Rotation = rot;
                ent.Velocity = vel;
                Vehicle v = ent as Vehicle;
                if (v != null)
                {
                    // Motor sofort weiterlaufen lassen (sonst klingt es wie ausgeschaltet)
                    Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, true, true, false);
                    Function.Call(Hash.SET_VEHICLE_FORWARD_SPEED, v.Handle, vel.Length());
                }
                lastPos = new Vector3(lastPos.X, lastPos.Y + dy, lastPos.Z);
                pos = ent.Position;
            }

            distance += (pos - lastPos).Length();
            lastPos = pos;
            float kmh = ent.Velocity.Length() * 3.6f;
            if (kmh > topSpeed) topSpeed = kmh;

            var hud = new GTA.UI.TextElement(string.Format(CultureInfo.InvariantCulture,
                "{0}   Top: {1}   Distance: {2}   Lane assist: {3}",
                FormatSpeed(kmh), FormatSpeed(topSpeed), FormatDistance((float)distance), laneAssist ? "ON" : "OFF"),
                new PointF(20f, 20f), 0.5f);
            hud.Outline = true;
            hud.Draw();
        }
    }

    // ---------------------------------------------------------- Menyoo-Export
    void ExportMenyoo()
    {
        Part floor, wall;
        if (!LoadParts(out floor, out wall)) return;

        float startY = TrackStartY;
        float exportLength = TrackEndY - TrackStartY;
        var layout = Layout(floor, wall, startY, exportLength, ExportWallLayers);

        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"ISO-8859-1\"?>");
        sb.AppendLine("<SpoonerPlacements>");
        sb.AppendLine("  <Note>Endless Speedtrack (straight, with walls). Start in the south, drive north.</Note>");
        sb.AppendLine("  <ClearDatabase>false</ClearDatabase>");
        sb.AppendLine("  <ClearWorld>0</ClearWorld>");
        sb.AppendLine("  <ClearMarkers>false</ClearMarkers>");
        sb.AppendLine("  <StartTaskSequencesOnLoad>true</StartTaskSequencesOnLoad>");
        sb.AppendLine("  <ReferenceCoords>");
        sb.AppendLine(string.Format(ci, "    <X>{0:0.###}</X>", TrackX));
        sb.AppendLine(string.Format(ci, "    <Y>{0:0.###}</Y>", startY + 30f));
        sb.AppendLine(string.Format(ci, "    <Z>{0:0.###}</Z>", TrackZ + 1.5f));
        sb.AppendLine("  </ReferenceCoords>");

        int handle = 100000;
        foreach (var pl in layout)
        {
            sb.AppendLine("  <Placement>");
            sb.AppendLine(string.Format(ci, "    <ModelHash>0x{0:x8}</ModelHash>", unchecked((uint)pl.Part.Model.Hash)));
            sb.AppendLine("    <Type>3</Type>");
            sb.AppendLine("    <Dynamic>false</Dynamic>");
            sb.AppendLine("    <FrozenPos>true</FrozenPos>");
            sb.AppendLine("    <HashName>" + pl.Part.Name + "</HashName>");
            sb.AppendLine("    <InitialHandle>" + (handle++).ToString(ci) + "</InitialHandle>");
            sb.AppendLine("    <ObjectProperties><TextureVariation>0</TextureVariation></ObjectProperties>");
            sb.AppendLine("    <OpacityLevel>255</OpacityLevel>");
            sb.AppendLine("    <LodDistance>16000</LodDistance>");
            sb.AppendLine("    <IsVisible>true</IsVisible>");
            sb.AppendLine("    <MaxHealth>1000</MaxHealth>");
            sb.AppendLine("    <Health>1000</Health>");
            sb.AppendLine("    <HasGravity>false</HasGravity>");
            sb.AppendLine("    <IsOnFire>false</IsOnFire>");
            sb.AppendLine("    <IsInvincible>true</IsInvincible>");
            sb.AppendLine("    <IsBulletProof>true</IsBulletProof>");
            sb.AppendLine("    <IsCollisionProof>false</IsCollisionProof>");
            sb.AppendLine("    <IsExplosionProof>true</IsExplosionProof>");
            sb.AppendLine("    <IsFireProof>true</IsFireProof>");
            sb.AppendLine("    <IsMeleeProof>true</IsMeleeProof>");
            sb.AppendLine("    <IsOnlyDamagedByPlayer>false</IsOnlyDamagedByPlayer>");
            sb.AppendLine("    <PositionRotation>");
            sb.AppendLine(string.Format(ci, "      <X>{0:0.####}</X>", pl.Pos.X));
            sb.AppendLine(string.Format(ci, "      <Y>{0:0.####}</Y>", pl.Pos.Y));
            sb.AppendLine(string.Format(ci, "      <Z>{0:0.####}</Z>", pl.Pos.Z));
            sb.AppendLine("      <Pitch>0</Pitch>");
            sb.AppendLine("      <Roll>0</Roll>");
            sb.AppendLine(string.Format(ci, "      <Yaw>{0:0.###}</Yaw>", pl.Part.Yaw));
            sb.AppendLine("    </PositionRotation>");
            sb.AppendLine("    <Attachment isAttached=\"false\" />");
            sb.AppendLine("  </Placement>");
        }
        sb.AppendLine("</SpoonerPlacements>");

        string gtaRoot = Directory.GetParent(BaseDirectory).FullName;
        string dir = Path.Combine(Path.Combine(gtaRoot, "menyooStuff"), "Spooner");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, "EndlessSpeedTrack.xml");
        File.WriteAllText(file, sb.ToString(), Encoding.GetEncoding("ISO-8859-1"));

        GTA.UI.Notification.Show(string.Format(ci,
            "~g~Menyoo file saved~s~~n~{0} parts, {1}~n~menyooStuff\\Spooner\\EndlessSpeedTrack.xml",
            layout.Count, FormatDistance(exportLength)));
    }

    // ---------------------------------------------------------------- Tasten
    void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == KeyBuild) BuildTrack();
        else if (e.KeyCode == KeyRemove) { RemoveTrack(); GTA.UI.Notification.Show("Speedtrack removed"); }
        else if (e.KeyCode == KeyUnits)
        {
            imperial = !imperial;
            GTA.UI.Notification.Show(imperial
                ? "Units: ~b~mph / miles~s~"
                : "Units: ~b~km/h / kilometers~s~");
        }
        else if (e.KeyCode == KeyExport) ExportMenyoo();
        else if (e.KeyCode == KeyLane)
        {
            laneAssist = !laneAssist;
            GTA.UI.Notification.Show(laneAssist
                ? "Lane assist ~g~ON~s~ (car stays centered)"
                : "Lane assist ~r~OFF~s~ (free steering)");
        }
    }
}
