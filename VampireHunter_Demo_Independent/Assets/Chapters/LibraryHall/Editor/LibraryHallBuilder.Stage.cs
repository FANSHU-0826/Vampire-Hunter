using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class LibraryHallBuilder
{
    // ------------------------------------------------------------ north gate

    static void BuildNorthGate()
    {
        var gate = Group("Door_To_Crypt_I", env);
        const float platformY = 0.9f;
        const float dx = 22f;

        var stone = new MB();
        var trim = new MB();

        // raised platform and the flight of steps at the R3 gap
        stone.Box(new Vector3(22f, platformY * .5f, 27.8f), new Vector3(16f, platformY, 4.4f), Quaternion.identity, 2.2f);
        // lowest tread at the south, rising north into the platform
        for (int i = 0; i < 4; i++)
        {
            float y = platformY * (i + 1) / 4f;
            float z = 25.06f + i * 0.22f;
            stone.Box(new Vector3(22f, y * .5f, z), new Vector3(6.4f, y, .44f), Quaternion.identity, 1.8f);
        }
        Block("Crypt platform", gate, new Vector3(22f, platformY * .5f, 27.8f), new Vector3(16f, platformY, 4.4f));
        for (int i = 0; i < 4; i++)
        {
            float y = platformY * (i + 1) / 4f;
            Block("Crypt step " + i, gate, new Vector3(22f, y * .5f, 25.06f + i * .22f),
                  new Vector3(6.4f, y, .44f));
        }

        // door surround: jambs and three orders of pointed moulding
        float halfW = 4.0f, spring = 7.8f, rise = 3.0f;
        for (int s = -1; s <= 1; s += 2)
        {
            stone.Box(new Vector3(dx + s * (halfW + .75f), platformY + (spring - platformY) * .5f, 29.35f),
                      new Vector3(1.5f, spring - platformY, 1.5f), Quaternion.identity, 2.0f);
            stone.Box(new Vector3(dx + s * (halfW + 1.9f), platformY + 5.6f, 29.55f),
                      new Vector3(1.4f, 11.2f, 1.1f), Quaternion.identity, 2.0f);
        }
        Vector3 left = new Vector3(dx - halfW, spring, 29.25f);
        Vector3 right = new Vector3(dx + halfW, spring, 29.25f);
        ArchRing(trim, left, right, rise, 0f, .55f, 1.05f, 1.7f, 18);
        ArchRing(trim, left, right, rise, .55f, .45f, 1.25f, 1.7f, 18);
        ArchRing(trim, left, right, rise, 1.0f, .42f, 1.45f, 1.7f, 18);
        stone.Box(new Vector3(dx, platformY + 1.2f, 29.55f), new Vector3(halfW * 2f + 3.6f, 2.4f, .8f),
                  Quaternion.identity, 2.2f);

        // the dark recess and the carved tympanum above the doors
        var recess = new MB();
        recess.Box(new Vector3(dx, platformY + 5.4f, 29.95f), new Vector3(halfW * 2f, 10.8f, .3f), Quaternion.identity, 2f);
        Emit("Crypt doorway recess", gate, recess, matWallDark, false, false);
        var tympanum = new MB();
        BuildArchPanel(tympanum, new Vector3(dx - halfW, platformY + 5.3f, 29.12f),
                       new Vector3(dx + halfW, platformY + 5.3f, 29.12f),
                       spring - platformY - 5.3f, rise, true);
        Emit("Crypt stone tympanum", gate, tympanum, matCarved, false);

        var doorLeft = DoorLeaf(gate, "CryptDoor_Left", new Vector3(dx - 3.95f, platformY, 29.15f), 1f, 5.4f);
        var doorRight = DoorLeaf(gate, "CryptDoor_Right", new Vector3(dx + 3.95f, platformY, 29.15f), -1f, 5.4f);

        var ledge = new MB();
        ledge.Box(new Vector3(dx, platformY + 5.55f, 29.1f), new Vector3(5.6f, .26f, .55f), Quaternion.identity, 1.2f);
        Emit("Crypt tympanum ledge", gate, ledge, matCarved, false);
        for (int i = 0; i < 7; i++)
        {
            var saint = Reuse(PrefabStatue, gate,
                new Vector3(dx - 2.1f + i * .7f, platformY + 5.7f, 29.05f), .95f, 180f);
            saint.name = "Tympanum saint " + i;
        }

        var dial = new MB();
        Vector3 dc = new Vector3(dx, 9.0f, 29.0f);
        RingDisc(dial, dc, 1.42f, 1.55f, .16f, Vector3.forward, 40, .8f);
        RingDisc(dial, dc, 1.06f, 1.18f, .12f, Vector3.forward, 36, .8f);
        RingDisc(dial, dc, .55f, .66f, .12f, Vector3.forward, 28, .8f);
        RingDisc(dial, dc, .1f, .28f, .2f, Vector3.forward, 18, .8f);
        for (int i = 0; i < 16; i++)
        {
            float a = Mathf.PI * 2f * i / 16f;
            Vector3 d = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
            dial.Box(dc + d * .78f, new Vector3(.07f, .34f, .12f), Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), .8f);
        }
        for (int i = 0; i < 8; i++)
        {
            float a = Mathf.PI * 2f * i / 8f + .2f;
            Vector3 d = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
            dial.Box(dc + d * 1.26f, new Vector3(.1f, .5f, .14f), Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), .8f);
        }
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.PI * 2f * i / 12f;
            Vector3 d = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
            dial.Box(dc + d * 1.55f, new Vector3(.16f, .2f, .18f), Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), .8f);
        }
        Emit("Crypt lock dial", gate, dial, matBrass, false);

        var dialLight = Group("Dial glow", lightsRoot).gameObject.AddComponent<Light>();
        dialLight.type = LightType.Point;
        dialLight.color = new Color(1f, .74f, .34f);
        dialLight.range = 7f;
        dialLight.intensity = 3.4f;
        dialLight.transform.position = new Vector3(dx, 9.0f, 27.4f);

        if (Detailed)
        {
            var wash = Group("Gate wash", lightsRoot).gameObject.AddComponent<Light>();
            wash.type = LightType.Point;
            wash.color = new Color(1f, .72f, .42f);
            wash.range = 16f;
            wash.intensity = 9f;
            wash.shadows = LightShadows.None;
            wash.transform.position = new Vector3(22f, 6.5f, 26.0f);
        }
        Emit("Crypt door stonework", gate, stone, matWall, true);
        Emit("Crypt door mouldings", gate, trim, matPale, false);

        // flanking statues and braziers
        foreach (float sx in new[] { 15.4f, 28.6f })
        {
            var ped = new MB();
            ped.Box(new Vector3(sx, platformY + .55f, 27.5f), new Vector3(1.6f, 1.1f, 1.6f), Quaternion.identity, 1.4f);
            ped.Box(new Vector3(sx, platformY + 1.2f, 27.5f), new Vector3(1.9f, .2f, 1.9f), Quaternion.identity, 1.4f);
            Emit("Statue pedestal", gate, ped, matPale, false);
            Block("Statue pedestal collision", gate, new Vector3(sx, platformY + .5f, 27.5f),
                  new Vector3(1.8f, 1f, 1.8f));
            var statue = Reuse(PrefabStatue, gate, new Vector3(sx, platformY + 1.3f, 27.5f), 3.7f, 180f);
            statue.name = "Crypt guardian statue";
        }
        Brazier(gate, new Vector3(18.5f, platformY, 27.0f));
        Brazier(gate, new Vector3(25.5f, platformY, 27.0f));

        Banner(gate, new Vector3(13.2f, 9.2f, 29.6f), 180f, 1.9f, 4.2f, matBanner);
        Banner(gate, new Vector3(30.8f, 9.2f, 29.6f), 180f, 1.9f, 4.2f, matBanner);
        Banner(gate, new Vector3(9.4f, 10.2f, 29.6f), 180f, 1.5f, 3.4f, matCloth);
        Banner(gate, new Vector3(34.6f, 10.2f, 29.6f), 180f, 1.5f, 3.4f, matCloth);
    }

    static Transform DoorLeaf(Transform gate, string name, Vector3 hinge, float dir, float height)
    {
        var pivot = Group(name, gate);
        pivot.position = hinge;
        var wood = new MB();
        var iron = new MB();
        for (int plank = 0; plank < 6; plank++)
            wood.Box(new Vector3(dir * (.33f + plank * .65f), height * .5f, 0f),
                     new Vector3(.61f, height, .26f), Quaternion.identity, 1.1f);
        for (int b = 0; b < 4; b++)
            iron.Box(new Vector3(dir * 1.97f, .55f + b * 1.25f, -.14f),
                     new Vector3(3.86f, .12f, .06f), Quaternion.identity, .8f);
        for (int v = 0; v < 3; v++)
            iron.Box(new Vector3(dir * (.48f + v * 1.5f), height * .5f, -.14f),
                     new Vector3(.1f, height - .2f, .05f), Quaternion.identity, .5f);
        for (int b = 0; b < 12; b++)
            iron.Cylinder(new Vector3(dir * Rand(.3f, 3.6f), Rand(.5f, height - .5f), -.16f),
                          .045f, .045f, .05f, 6, .4f, true, true);
        iron.Ring(new Vector3(dir * 1.6f, 2.6f, -.17f), .12f, .2f, .06f, 10, .4f);
        Emit("Leaf planks", pivot, wood, Detailed && matDetailDoor ? matDetailDoor : matDoor, false);
        Emit("Leaf ironwork", pivot, iron, matIron, false);
        return pivot;
    }

    static void BuildSouthEntrance()
    {
        var entry = Group("Door_To_Courtyard_A", env);
        var stone = new MB();
        var trim = new MB();
        const float dx = 21f, halfW = 2.6f, spring = 4.4f, rise = 1.9f;

        stone.Box(new Vector3(dx, 2.6f, -.15f), new Vector3(9f, 5.2f, .5f), Quaternion.identity, 2f);
        var recess = new MB();
        recess.Box(new Vector3(dx, spring * .5f, .12f), new Vector3(halfW * 2f, spring, .12f), Quaternion.identity, 2f);
        Emit("Entrance dark passage", entry, recess, matWallDark, false, false);

        for (int s = -1; s <= 1; s += 2)
            stone.Box(new Vector3(dx + s * (halfW + .62f), spring * .5f, .3f),
                      new Vector3(1.3f, spring, 1.0f), Quaternion.identity, 1.8f);
        Vector3 l = new Vector3(dx - halfW, spring, .3f), r = new Vector3(dx + halfW, spring, .3f);
        ArchRing(trim, l, r, rise, 0f, .42f, .95f, 1.6f, 14);
        ArchRing(trim, l, r, rise, .42f, .34f, 1.1f, 1.6f, 14);
        Emit("Entrance stonework", entry, stone, matWall, true);
        Emit("Entrance mouldings", entry, trim, matPale, false);

        Banner(entry, new Vector3(16.4f, 6.6f, .75f), 0f, 1.7f, 3.4f, matBanner);
        Banner(entry, new Vector3(25.6f, 6.6f, .75f), 0f, 1.7f, 3.4f, matBanner);
        Candelabra(entry, new Vector3(15.0f, 0, 3.0f), 1.6f, true);
        Candelabra(entry, new Vector3(27.0f, 0, 3.0f), 1.6f, true);
        Brazier(entry, new Vector3(12.6f, 0, 1.4f));
        Brazier(entry, new Vector3(29.4f, 0, 1.4f));
    }

    // ---------------------------------------------------------- furnishing

    static void Island(Transform parent, Vector3 pos, float length, float yaw, string name)
    {
        PlaceBookcase(parent, name, pos, yaw, length, 1.15f, 4.35f);
        Block(name + " collision", parent, pos + Vector3.up * 2.2f,
              new Vector3(length, 4.4f, 1.15f), true, yaw);
    }

    static void BuildFurnishing()
    {
        var shelves = Group("Static_Bookshelves", env);
        var props = decor;

        // rank partitions; R1 and R2 carry the rotating shelves in their gaps
        RankAlongX(shelves, "Rank_R1_SouthFace", 8.5f, 1.2f, 40.8f, R1.x, GapHalf, 4.35f);
        RankAlongZ(shelves, "Rank_R2_WestFace", 27f, 9.2f, 24.3f, R2.z, GapHalf, 4.35f);
        NorthParapet(shelves);

        // wall shelving in the aisles
        RankAlongZ(shelves, "West_Aisle_Shelves", 1.35f, 9.4f, 23.6f, -99f, 0f, 2.95f, 1.05f);
        RankAlongZ(shelves, "East_Aisle_Shelves", 40.65f, 9.4f, 23.6f, -99f, 0f, 2.95f, 1.05f);
        RankAlongZ(shelves, "South_West_Shelves", 1.35f, 1.6f, 7.4f, -99f, 0f, 4.2f, 1.05f);
        RankAlongX(shelves, "South_East_Wall_Shelves", 1.35f, 29f, 40.6f, -99f, 0f, 4.2f, 1.05f);

        // freestanding islands in the nave
        Island(shelves, new Vector3(13.2f, 0, 12.2f), 4.6f, 0f, "Island_W1");
        Island(shelves, new Vector3(13.2f, 0, 18.0f), 4.6f, 0f, "Island_W2");
        Island(shelves, new Vector3(25.4f, 0, 12.2f), 4.2f, 0f, "Island_E1");
        Island(shelves, new Vector3(25.4f, 0, 20.6f), 4.2f, 0f, "Island_E2");
        Island(shelves, new Vector3(15.4f, 0, 15.2f), 3.8f, 90f, "Island_C1");
        Island(shelves, new Vector3(15.4f, 0, 21.0f), 3.8f, 90f, "Island_C2");
        Island(shelves, new Vector3(31.6f, 0, 11.8f), 3.6f, 0f, "Archive_1");
        Island(shelves, new Vector3(31.6f, 0, 22.0f), 3.6f, 0f, "Archive_2");
        Island(shelves, new Vector3(36.4f, 0, 16.6f), 4.2f, 90f, "Archive_3");

        // rotating shelves
        RotatingShelf("R1", R1, 0f, 5.4f);
        RotatingShelf("R2", R2, 90f, 5.4f);
        RotatingShelf("R3", R3, 0f, 7.2f);
        FloorScratch(R1, 3.6f, env);
        FloorScratch(R2, 3.6f, env);
        FloorScratch(R3, 3.6f, env);

        // carpets
        Carpet(props, "Nave_runner", new Vector3(21f, 0, 15.6f), 3.4f, 27.2f);
        Carpet(props, "Layout_map_rug", new Vector3(21f, 0, 4.9f), 8.2f, 5.6f);
        Carpet(props, "Archive_rug", new Vector3(34.4f, 0, 19.4f), 5.4f, 4.2f);
        Carpet(props, "Platform_rug", new Vector3(22f, .92f, 27.6f), 7.2f, 3.2f);

        // temporary library threshold at the courtyard door
        var mapTable = Group("MapTable_B", props);
        Table(mapTable, "Table", B + Vector3.up * 0f, 4.4f, 2.1f, .95f, 0f, matWoodWarm);
        var parch = new MB();
        Vector3 p0 = B + new Vector3(-1.5f, .97f, -.65f), p1 = B + new Vector3(1.5f, .97f, -.65f);
        Vector3 p2 = B + new Vector3(1.5f, .97f, .65f), p3 = B + new Vector3(-1.5f, .97f, .65f);
        parch.Quad(p0, p1, p2, p3, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
        Emit("Layout map of Elias Voss", mapTable, parch, matParchment, false, false);
        Candle(B + new Vector3(-1.7f, .97f, .55f), .34f, .06f);
        Candle(B + new Vector3(1.65f, .97f, .45f), .28f, .055f);
        Candle(B + new Vector3(.2f, .97f, -.95f), .24f, .05f);
        Chair(props, new Vector3(B.x - 1.5f, 0, B.z + 2.3f), 180f);
        Chair(props, new Vector3(B.x + 1.6f, 0, B.z + 2.2f), 180f);
        Candelabra(props, new Vector3(B.x + 4.1f, 0, B.z - .4f), 1.5f, true);

        // reading desks and study clutter
        var desk = Group("Diary_I_C", props);
        Table(desk, "Reading desk", C + new Vector3(0, 0, 0), 2.4f, 1.4f, .92f, 12f, matWood);
        var bookStack = new MB();
        for (int i = 0; i < 5; i++)
            bookStack.Box(C + new Vector3(.2f, .96f + i * .09f, .1f),
                          new Vector3(.5f - i * .03f, .085f, .36f), Quaternion.Euler(0, 8f * i, 0), .9f);
        Emit("Diary books", desk, bookStack, matBooks, false);
        Candle(C + new Vector3(-.8f, .92f, -.4f), .3f, .05f);
        Chair(props, C + new Vector3(1.1f, 0, 1.3f), 190f);

        var desk2 = Group("ArchiveDrive_G", props);
        Table(desk2, "Archive drive desk", G, 3.4f, 1.8f, .95f, -8f, matWood);
        var machine = new MB();
        machine.Box(G + Vector3.up * 1.2f, new Vector3(1.5f, .6f, 1.0f), Quaternion.Euler(0, -8f, 0), 1.2f);
        Gear(machine, G + new Vector3(0, 1.55f, 0), .46f, new Vector3(0, 0, 1), 14, .7f);
        Gear(machine, G + new Vector3(.62f, 1.35f, 0), .3f, new Vector3(.34f, 0, .94f), 12, .7f);
        Emit("North drive mechanism", desk2, machine, matBrass, false);
        Candle(G + new Vector3(-1.3f, .95f, .6f), .32f, .05f);
        Chair(props, G + new Vector3(0, 0, -1.9f), 172f);

        // the reset lever J
        var lever = new MB();
        lever.Box(J + Vector3.up * .45f, new Vector3(.5f, .9f, .5f), Quaternion.identity, 1f);
        lever.Cylinder(J + Vector3.up * 1.05f, .07f, .06f, .8f, 8, .5f, true, true);
        lever.Cylinder(J + Vector3.up * 1.5f, .12f, .12f, .16f, 8, .5f, true, true);
        Emit("Reset lever J", props, lever, matBrass, false);
        Block("Reset lever collision", props, J + Vector3.up * .5f, new Vector3(.6f, 1f, .6f));

        Ladder(props, new Vector3(11.6f, 0, 12.2f), 90f, 3.4f);
        Ladder(props, new Vector3(25.2f, 0, 20.6f), 90f, 3.4f);
        Ladder(props, new Vector3(14.9f, 0, 18.0f), 0f, 3.4f);
        Ladder(props, new Vector3(23.9f, 0, 12.2f), 0f, 3.4f);
        Ladder(props, new Vector3(30.4f, 0, 11.8f), 0f, 3.4f);

        // reading desks in the nave, as in the concept panorama
        foreach (var deskPos in new[] { new Vector3(16.6f, 0, 13.2f), new Vector3(26.2f, 0, 18.6f) })
        {
            var reading = Group("Reading table", props);
            Table(reading, "Reading table", deskPos, 2.8f, 1.5f, .92f, 6f, matWoodWarm);
            var clutter = new MB();
            for (int i = 0; i < 4; i++)
                clutter.Box(deskPos + new Vector3(-.9f + i * .35f, .97f + i * .05f, .2f),
                            new Vector3(.42f, .07f, .3f), Quaternion.Euler(0, 8f * i, 0), .8f,
                            new Vector2(Rand(0f, 4f), 0f));
            clutter.Box(deskPos + new Vector3(.8f, 1.0f, -.25f), new Vector3(.36f, .05f, .5f),
                        Quaternion.Euler(0, -14f, 0), .9f);
            Emit("Desk books", reading, clutter, matBooks, false);
            Candle(deskPos + new Vector3(1.05f, .97f, .35f), .3f, .05f);
            Chair(props, deskPos + new Vector3(-.2f, 0, 1.35f), 186f);
            Chair(props, deskPos + new Vector3(.3f, 0, -1.35f), 6f);
            BookPile(props, deskPos + new Vector3(1.5f, 0, .7f), 3);
        }
        if (!Detailed)
        {
            Armillary(props, new Vector3(5.4f, 0, 5.2f));
            Armillary(props, new Vector3(36.8f, 0, 21.6f));
        }

        // right foreground guardian, as in the panorama
        var guardian = Group("Foreground guardian", props);
        var ped = new MB();
        ped.Box(new Vector3(37.6f, .6f, 4.0f), new Vector3(2.0f, 1.2f, 2.0f), Quaternion.identity, 1.4f);
        Emit("Guardian pedestal", guardian, ped, matPale, false);
        Reuse(PrefabStatue, guardian, new Vector3(37.6f, 1.2f, 4.0f), 4.4f, 215f);
        Block("Guardian collision", guardian, new Vector3(37.6f, .8f, 4.0f), new Vector3(2f, 1.6f, 2f));

        var hero = Group("West guardian", props);
        var heroPed = new MB();
        heroPed.Box(new Vector3(4.6f, .55f, 22.6f), new Vector3(1.8f, 1.1f, 1.8f), Quaternion.identity, 1.4f);
        Emit("West guardian pedestal", hero, heroPed, matPale, false);
        Reuse(PrefabStatue, hero, new Vector3(4.6f, 1.1f, 22.6f), 3.6f, 140f);

        ShelfCandles(props, new Vector3(13.2f, 0, 12.2f), 4.45f, true);
        ShelfCandles(props, new Vector3(13.2f, 0, 18.0f), 4.45f, true);
        ShelfCandles(props, new Vector3(25.4f, 0, 12.2f), 4.45f, true);
        ShelfCandles(props, new Vector3(25.4f, 0, 20.6f), 4.45f, true);
        ShelfCandles(props, new Vector3(31.6f, 0, 11.8f), 4.45f, true);
        ShelfCandles(props, new Vector3(31.6f, 0, 22.0f), 4.45f, true);
        Chandelier(props, new Vector3(21f, 0, 11.5f), 15.8f, 1.05f);
        Chandelier(props, new Vector3(21f, 0, 19.0f), 15.8f, 1.05f);
        Globe(props, new Vector3(7.2f, 0, 12.8f));
        Globe(props, new Vector3(38.4f, 0, 17.4f));
        BookPile(props, new Vector3(17.2f, .0f, 6.2f), 5);
        BookPile(props, new Vector3(25.6f, .0f, 6.4f), 4);
        BookPile(props, new Vector3(34.0f, .0f, 21.6f), 4);
        BookPile(props, new Vector3(12.4f, .0f, 23.2f), 6);
        Candelabra(props, new Vector3(9.0f, 0, 10.4f), 1.7f, true);
        Candelabra(props, new Vector3(9.0f, 0, 19.0f), 1.7f, true);
        Candelabra(props, new Vector3(33.0f, 0, 10.6f), 1.7f, true);
        Candelabra(props, new Vector3(33.0f, 0, 22.6f), 1.7f, true);
        Candelabra(props, new Vector3(4.5f, 0, 12.6f), 1.5f, false);
        Candelabra(props, new Vector3(37.4f, 0, 12.4f), 1.5f, false);

        // candle sconces on the arcade piers, as in the concept panorama
        int sconceIndex = 0;
        foreach (float x in new[] { ArcadeWest, ArcadeEast })
            foreach (float z in BayZ)
            {
                float dir = x < 21 ? 1f : -1f;
                Sconce(props, new Vector3(x + dir * 1.15f, 3.9f, z), x < 21 ? 90f : 270f,
                       sconceIndex % 2 == 0);
                sconceIndex++;
            }

        // ivy on columns and the north wall
        foreach (float x in new[] { ArcadeWest, ArcadeEast })
            foreach (float z in BayZ)
                if (rng.NextDouble() < .8)
                {
                    var ivy = Reuse(PrefabIvy, decor, new Vector3(x + (x < 21 ? .9f : -.9f), 5.4f, z + .3f),
                                    Rand(2.2f, 3.6f), Rand(0, 360), false);
                    ivy.name = "Ivy on arcade";
                }
        for (int i = 0; i < 8; i++)
            Reuse(PrefabIvy, decor, new Vector3(Rand(2f, 40f), Rand(6f, 13f), 29.5f), Rand(2f, 3.4f), 180f, false);

        Rubble(props, 30.6f, 8.9f, 9);
        Rubble(props, 8.4f, 24.0f, 8);
        Rubble(props, 40.2f, 8.6f, 7);
        Rubble(props, 2.2f, 17.4f, 6);

        // ruined courtyard apron in front of the entrance, seen when the south
        // wall is cut away behind the camera
        var apron = Group("Courtyard apron", env);
        var apronBal = new MB();
        BalustradeRun(apronBal, new Vector3(3.0f, 0f, -4.2f), new Vector3(17.6f, 0f, -4.2f), 1.08f);
        BalustradeRun(apronBal, new Vector3(26.4f, 0f, -4.2f), new Vector3(39.0f, 0f, -4.2f), 1.08f);
        for (int i = 0; i < 3; i++)
            apronBal.Box(new Vector3(17.0f - i * .9f, .45f, -4.2f), new Vector3(1.1f, .9f - i * .24f, 1.0f),
                         Quaternion.Euler(0, 12f * i, 0), 1.6f);
        Emit("Courtyard balustrade", apron, apronBal, matPale, false);
        Rubble(apron, 11.0f, -3.2f, 6);
        Rubble(apron, 31.5f, -3.4f, 7);
        var fallen = new MB();
        fallen.Cylinder(new Vector3(7.2f, .42f, -2.6f), .5f, .5f, 6.4f, 10, 1.6f, true, true);
        Emit("Fallen column drum", apron, fallen, matWall, false);
        for (int i = 0; i < 4; i++)
            Reuse(PrefabIvy, apron, new Vector3(9.0f + i * 8.4f, 1.1f, -4.3f), Rand(1.8f, 2.8f), 0f, false);

        FlushCandles(props, "Loose candles");
    }

    static void NorthParapet(Transform parent)
    {
        var mb = new MB();
        var cap = new MB();
        const float z = 24.5f;
        foreach (var span in new[] { new Vector2(1.2f, 19.0f), new Vector2(25.0f, 40.8f) })
        {
            float len = span.y - span.x;
            mb.Box(new Vector3((span.x + span.y) * .5f, .75f, z), new Vector3(len, 1.5f, .9f), Quaternion.identity, 2f);
            BalustradeRun(cap, new Vector3(span.x, 1.5f, z), new Vector3(span.y, 1.5f, z), .95f);
            Block("North parapet", parent, new Vector3((span.x + span.y) * .5f, .75f, z),
                  new Vector3(len, 1.5f, .9f));
        }
        Emit("North_Platform_Parapet", parent, mb, matWall, false);
        Emit("North_Platform_Balustrade", parent, cap, matPale, false);
    }

    static void Rubble(Transform parent, float x, float z, int count)
    {
        var mb = new MB();
        for (int i = 0; i < count; i++)
        {
            float a = Rand(0, Mathf.PI * 2f), d = Rand(0, 1.9f);
            Vector3 p = new Vector3(x + Mathf.Sin(a) * d, Rand(.08f, .34f), z + Mathf.Cos(a) * d);
            mb.Box(p, new Vector3(Rand(.2f, .8f), Rand(.2f, .6f), Rand(.24f, .7f)),
                   Quaternion.Euler(Rand(-18, 18), Rand(0, 360), Rand(-16, 16)), 1.2f);
        }
        Emit("Collapsed masonry", parent, mb, matMoss, false);
    }
}
