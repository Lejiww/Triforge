using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.ZeldaRtl;
using static Triforge.ZeldaGame.TypeHelpers;
using Triforge.Diagnostics;

namespace Triforge.ZeldaGame;

/// <summary>
/// Messaging, text rendering, overworld/dungeon map, game over, save/quit, flute menu.
/// Ported from messaging.c / messaging.h
/// </summary>
public static partial class Messaging
{
    // Helper: sign8/sign16/swap16
    private static bool sign8(int v) => (v & 0x80) != 0;
    private static bool sign16(int v) => (v & 0x8000) != 0;
    private static ushort swap16(ushort v) => (ushort)((v >> 8) | (v << 8));

    // SNES register constants (low byte only, as used in HdmaSetup calls)
    private const byte kM7A_lo = 0x1b;
    private const byte kM7D_lo = 0x1e;

    private static void LinkOam_Main() { PlayerOam.LinkOam_Main(); }
    private static void Hud_FloorIndicator() { Hud.Hud_FloorIndicator(); }
    private static void OrientLampLightCone() { Dungeon.OrientLampLightCone(); }
    private static void OverworldOverlay_HandleRain() { Overworld.OverworldOverlay_HandleRain(); }
    private static void Dungeon_PushBlock_Handler() { Dungeon.Dungeon_PushBlock_Handler(); }
    private static void EnableForceBlank() { LoadGfx.EnableForceBlank(); }
    private static void EraseTileMaps_normal() { LoadGfx.EraseTileMaps_normal(); }
    private static void EraseTileMaps_dungeonmap() { LoadGfx.EraseTileMaps_dungeonmap(); }
    private static void InitializeTilesets() { LoadGfx.InitializeTilesets(); }
    private static void Graphics_LoadChrHalfSlot() { LoadGfx.Graphics_LoadChrHalfSlot(); }
    private static void LoadActualGearPalettes() { LoadGfx.LoadActualGearPalettes(); }
    private static void LoadOverworldMapPalette() { LoadGfx.LoadOverworldMapPalette(); }
    private static void Palette_Load_SpriteEnvironment_Dungeon() { LoadGfx.Palette_Load_SpriteEnvironment_Dungeon(); }
    private static void Palette_Load_SpriteMain() { LoadGfx.Palette_Load_SpriteMain(); }
    private static void Palette_Load_DungeonMapBG() { LoadGfx.Palette_Load_DungeonMapBG(); }
    private static void Palette_Load_DungeonMapSprite() { LoadGfx.Palette_Load_DungeonMapSprite(); }
    private static void Palette_Load_HUD() { LoadGfx.Palette_Load_HUD(); }
    private static void IrisSpotlight_close() { LoadGfx.IrisSpotlight_close(); }
    private static void IrisSpotlight_ConfigureTable() { LoadGfx.IrisSpotlight_ConfigureTable(); }
    private static void PaletteFilter_RestoreBGSubstractiveStrict() { LoadGfx.PaletteFilter_RestoreBGSubstractiveStrict(); }
    private static void PaletteFilter_RestoreBGAdditiveStrict() { LoadGfx.PaletteFilter_RestoreBGAdditiveStrict(); }
    private static void AdjustLinkBunnyStatus() { Overworld.AdjustLinkBunnyStatus(); }
    private static void ForceNonbunnyStatus() { Overworld.ForceNonbunnyStatus(); }
    private static void Link_ResetProperties_C() { Player.Link_ResetProperties_C(); }
    private static void LoadOverworldSongs() { Misc.LoadOverworldSongs(); }
    private static void LoadDungeonRoomRebuildHUD() { Misc.LoadDungeonRoomRebuildHUD(); }
    private static void Main_ShowTextMessage() { Misc.Main_ShowTextMessage(); }
    private static void Overworld_DwDeathMountainPaletteAnimation() { Overworld.Overworld_DwDeathMountainPaletteAnimation(); }
    private static void Overworld_SetFixedColAndScroll() { Overworld.Overworld_SetFixedColAndScroll(); }
    private static void Overworld_LoadAndBuildScreen() { Overworld.Overworld_LoadAndBuildScreen(); }
    private static void Overworld_LoadOverlays2() { Overworld.Overworld_LoadOverlays2(); }
    private static void FluteMenu_LoadTransport() { Overworld.FluteMenu_LoadTransport(); }
    private static void FluteMenu_LoadSelectedScreenPalettes() { Overworld.FluteMenu_LoadSelectedScreenPalettes(); }
    private static void ApplyPaletteFilter_bounce() { LoadGfx.ApplyPaletteFilter_bounce(); }
    private static void Dungeon_ApproachFixedColor_variable(byte a) { Dungeon.Dungeon_ApproachFixedColor_variable(a); }
    private static void WaterFlood_BuildOneQuadrantForVRAM() { Dungeon.WaterFlood_BuildOneQuadrantForVRAM(); }
    private static void NMI_UploadTilemap() { Nmi.NMI_UploadTilemap(); }
    private static void Dungeon_PrepareNextRoomQuadrantUpload() { Dungeon.Dungeon_PrepareNextRoomQuadrantUpload(); }
    private static void RecoverPegGFXFromMapping() { LoadGfx.RecoverPegGFXFromMapping(); }
    private static void Dungeon_RestoreStarTileChr() { LoadGfx.Dungeon_RestoreStarTileChr(); }
    private static void AddBirdTravelSomething(byte a, byte y) { Ancilla.AddBirdTravelSomething(a, y); }
    private static void ConfigureRevivalAncillae() { Ancilla.ConfigureRevivalAncillae(); }
    private static void RevivalFairy_Main() { Ancilla.RevivalFairy_Main(); }
    private static void GameOverText_Draw() { Ancilla.GameOverText_Draw(); }
    private static void Attract_DecompressStoryGFX() { LoadGfx.Attract_DecompressStoryGFX(); }
    private static void ResetHUDPalettes4and5() { LoadGfx.ResetHUDPalettes4and5(); }

    // ========== Static Data Tables ==========

    private static readonly sbyte[] kDungMap_Tab0 = { -1, -1, -1, -1, -1, 2, 0, 10, 4, 8, -1, 6, 12, 14 };
    private static readonly ushort[] kDungMap_Tab1 = { 0x2108, 0x2109, 0x2109, 0x210a, 0x210b, 0x210c, 0x210d, 0x211d };
    private static readonly ushort[] kDungMap_Tab2 = { 0x2118, 0x2119, 0xa109, 0x211a, 0x211b, 0x211c, 0x2118, 0xa11d };
    private static byte[] kDungMap_Tab3 => VersionTables.Bytes("kDungMap_Tab3", kDungMap_Tab3_Own);
    private static readonly byte[] kDungMap_Tab3_Own = { 0x60, 0x84, 0, 0xb, 0x32, 0x21, 0x33, 0x21, 0x38, 0x21, 0x3a, 0x21, 0x7f, 0x20 };
    private static byte[] kDungMap_Tab4 => VersionTables.Bytes("kDungMap_Tab4", kDungMap_Tab4_Own);
    private static readonly byte[] kDungMap_Tab4_Own = { 0x60, 0xa4, 0, 0xb, 0x42, 0x21, 0x43, 0x21, 0x49, 0x21, 0x4a, 0x21, 0x7f, 0x20 };
    private static readonly ushort[] kDungMap_Tab8 = { 0x1b28, 0x1b29, 0x1b2a, 0x1b2b, 0x1b2c, 0x1b2d, 0x1b2e };
    private static readonly ushort[] kDungMap_Tab6 = {
        0xaa10, 0x100, 0x1b2f, 0xc910, 0x300, 0x1b2f, 0x1b2e, 0xe510, 0xb00, 0x1b2f, 0x1b2e, 0x5b2f, 0x1b2f, 0x1b2e, 0x1b2e,
        0x311, 0x100, 0x1b2f, 0x411, 0xc40, 0x1b2e
    };
    private static readonly ushort[] kDungMap_Tab5 = { 0x21, 0x23, 0x20, 0x21, 0x70, 0x12, 0x11, 0x212, 2, 0x217, 0x160, 0x12, 0x113, 0x171 };
    private static readonly ushort[] kDungMap_Tab7 = { 0x1223, 0x1263, 0x12a3, 0x12e3, 0x1323, 0x11e3, 0x11a3, 0x1163, 0x1123 };
    private static readonly ushort[] kDungMap_Tab9 = { 0xf26, 0xf27, 0x4f27, 0x4f26, 0x8f26, 0x8f27, 0xcf27, 0xcf26 };
    private static readonly ushort[] kDungMap_Tab10 = { 0xe2, 0xf8, 0x3a2, 0x3b8 };
    private static readonly ushort[] kDungMap_Tab11 = { 0x1f19, 0x5f19, 0x9f19, 0xdf19 };
    private static readonly ushort[] kDungMap_Tab12 = { 0xe4, 0x3a4 };
    private static readonly ushort[] kDungMap_Tab13 = { 0x1f1a, 0x9f1a };
    private static readonly ushort[] kDungMap_Tab14 = { 0x122, 0x138 };
    private static readonly ushort[] kDungMap_Tab15 = { 0x1f1b, 0x5f1b };
    private static readonly ushort[] kDungMap_Tab16 = { 0x1f1e, 0x1f1f, 0x1f20, 0x1f21, 0x1f22, 0x1f23, 0x1f24, 0x1f25 };

    private static readonly ushort[] kDungMap_Tab23 = {
        0xb61, 0x5361, 0x8b61, 0x8b62, 0xb60, 0xb63, 0x8b60, 0xb64, 0xb00, 0xb00, 0xb65, 0xb66, 0xb67, 0x4b67, 0x9367, 0xd367,
        0xb60, 0x5360, 0x8b60, 0xcb60, 0xb6a, 0x4b6a, 0x4b6d, 0xb6d, 0x1368, 0x1369, 0xb00, 0xb00, 0xb6a, 0x136b, 0xb6c, 0xb6d,
        0x136e, 0x4b6e, 0xb00, 0xb00, 0x136f, 0xb00, 0xb00, 0xb00, 0x1340, 0xb00, 0xb78, 0x1744, 0x536d, 0x136d, 0x4b76, 0xb76,
        0xb70, 0xb71, 0xb72, 0x8b71, 0xb75, 0xb76, 0x8b75, 0x8b76, 0xb00, 0xb53, 0xb00, 0xb55, 0x1354, 0x5354, 0xb00, 0xb00,
        0x4b53, 0xb00, 0xb56, 0xb57, 0xb00, 0xb59, 0xb00, 0x135e, 0x135a, 0x135b, 0x135f, 0x535f, 0xb5c, 0xb5d, 0x535e, 0xcb58,
        0xb50, 0x4b50, 0x1352, 0x5352, 0xb00, 0xb40, 0x1345, 0xb46, 0x8b42, 0xb47, 0xb42, 0xb49, 0x1348, 0x5348, 0x174a, 0x574a,
        0x4b47, 0xcb42, 0x4b49, 0x4b42, 0xb00, 0xb4b, 0xb00, 0xb4d, 0xb4c, 0x4b4c, 0xb4e, 0x4b4e, 0xb51, 0xb44, 0xb00, 0xb00,
        0xb4f, 0x4b4f, 0x934f, 0xd34f, 0xb00, 0xb00, 0xb00, 0xb40, 0xb00, 0xb41, 0xb00, 0xb42, 0xb00, 0xb00, 0xb43, 0xb43,
        0xb00, 0xb00, 0x9344, 0xb00, 0x1340, 0xb00, 0x1341, 0xb00, 0x1740, 0xb40, 0xb42, 0xb7d, 0x4b7a, 0xb7a, 0xb7e, 0x4b7e,
        0xb40, 0x8b4d, 0x4bba, 0xb55, 0xb40, 0x8b55, 0x1378, 0xcb53, 0x4b76, 0x4b75, 0x13bb, 0x53bb, 0x4b7f, 0x4b42, 0xb83, 0x13bc,
        0xb00, 0xb00, 0xb79, 0xb00, 0xb6e, 0x4b7c, 0xb00, 0xb41, 0x1340, 0x8b55, 0xb42, 0xb7b, 0x8b42, 0x9344, 0x1341, 0xb00,
        0xb53, 0x9344, 0x8b53, 0x9344, 0x8b42, 0x9344, 0xb42, 0x9344, 0x934d, 0xb00, 0x8b53, 0x9344, 0xb00, 0xb00, 0xb40, 0xb00,
        0xb41, 0xb00, 0x1384, 0xb00, 0xbb8, 0x13b9, 0x4b85, 0xcb7c, 0xb87, 0x13b0, 0x4b7b, 0x9344, 0xb00, 0xb00, 0xb40, 0xb00,
        0xb91, 0x5391, 0xb9c, 0x4b9c, 0x8b42, 0x1392, 0xb93, 0x1394, 0xb95, 0xb96, 0x9395, 0x8b96, 0xb97, 0xb98, 0x8b97, 0x8b98,
        0x1799, 0x5799, 0x9799, 0xd799, 0x4b98, 0x4b97, 0xcb98, 0xcb97, 0x937b, 0xb00, 0xb7b, 0xb00, 0xba6, 0x4ba6, 0xcb7a, 0x8b7a,
        0xb8e, 0x4b8e, 0x938e, 0xcb8e, 0x934d, 0xb8f, 0x1390, 0x5390, 0xb00, 0xb00, 0xb00, 0x8b48, 0xb00, 0x934e, 0xb00, 0x8b4d,
        0x8b72, 0x1346, 0xb45, 0xb46, 0x5744, 0x1744, 0xb00, 0xb00, 0x134d, 0xb00, 0x8b54, 0xb00, 0x1349, 0x1349, 0xb00, 0xb00,
        0xb4b, 0x8b48, 0xb72, 0x4b72, 0xb00, 0xb74, 0xb00, 0xbb0, 0xb71, 0x1747, 0x17af, 0xb4b, 0xb6f, 0x1370, 0xb4b, 0xb00,
        0xb6b, 0x8b6c, 0x8b6b, 0xbad, 0xb73, 0xb00, 0x13ae, 0xb46, 0x176b, 0x576b, 0xb6a, 0x4b6a, 0x1368, 0x5368, 0x1369, 0x5369,
        0x8b4e, 0xb00, 0x9354, 0xb00, 0xb00, 0xb00, 0xb00, 0x5377, 0xb00, 0x974d, 0xb00, 0x4b7b, 0xb40, 0x8b4d, 0xb51, 0xb8d,
        0x537a, 0x137a, 0x4b42, 0x8b40, 0xb00, 0xb00, 0xb00, 0xb00, 0xb00, 0xb00, 0xb40, 0xb00, 0xcb7a, 0x576e, 0xb00, 0xb00,
        0xb6e, 0xb9f, 0xb00, 0x4ba5, 0x13a0, 0x13a1, 0xba2, 0xba3, 0xba4, 0xb00, 0xba5, 0xb00, 0xb40, 0x8b55, 0xb42, 0xcb87,
        0x8b95, 0xba7, 0x8b42, 0xbaf, 0x4b78, 0xb00, 0x4b78, 0xb00, 0x8b42, 0xb51, 0xb78, 0x8b51, 0xba8, 0xba9, 0xbac, 0x8ba9,
        0xbaa, 0x17ab, 0x13b4, 0x8bab, 0x17b1, 0xb41, 0x4b44, 0x4b42, 0xb00, 0xbad, 0xb00, 0x13ae, 0x1340, 0xbb7, 0xb42, 0xbb6,
        0xb00, 0xb00, 0x139d, 0x139e, 0xb00, 0xb00, 0xb00, 0xb79, 0xb00, 0xb00, 0x8b42, 0xb86, 0xb42, 0x8b7b, 0x8b42, 0xb7b,
        0xb87, 0x8b7b, 0x9387, 0xb7b, 0xb40, 0x13b3, 0x1378, 0xb8d, 0x8b42, 0xb88, 0x5378, 0xb40, 0x4b44, 0xd342, 0x97b5, 0x4b78,
        0x13b3, 0x8b55, 0x4b7b, 0xb8d, 0xb89, 0x138a, 0xb8b, 0xb8c, 0xb00, 0xb7c, 0xb00, 0xb00, 0xb00, 0x9348, 0xb00, 0xb56,
        0xb00, 0xb00, 0xb88, 0xb00, 0xb00, 0xb48, 0xb00, 0xb00, 0xb00, 0x9348, 0x1786, 0xb65, 0xb00, 0xb00, 0xcb5a, 0xb00,
        0xb00, 0x5388, 0xb00, 0xb00, 0x4b5a, 0xb00, 0xb00, 0xb00, 0xb00, 0xcb5b, 0x13ab, 0xbac, 0xcb5a, 0xb00, 0x137e, 0xb00,
        0xb00, 0x137e, 0xb00, 0xb00, 0xb00, 0x8b48, 0x1783, 0x1384, 0xb00, 0xb00, 0x1385, 0xb00, 0xb00, 0x537e, 0xb00, 0xb00,
        0xb00, 0x8b48, 0xb43, 0xcb43, 0xb00, 0xb00, 0x1379, 0x137a, 0xb5a, 0x137b, 0xb00, 0xb00, 0xb00, 0x8b48, 0x137f, 0x1380,
        0xb00, 0xb00, 0x1381, 0x1382, 0xb00, 0xb48, 0xb00, 0xb00, 0xb00, 0xb00, 0x1387, 0x1377, 0x5746, 0xb47, 0x1349, 0xb48,
        0x1375, 0x4b42, 0x174a, 0x574a, 0xb43, 0x1344, 0xb45, 0x1746, 0x1742, 0x5742, 0x8b42, 0xcb42, 0x1375, 0x5375, 0x8b42, 0xcb42,
        0x4b40, 0x1340, 0xb41, 0x4b41, 0x4b46, 0xb71, 0x1786, 0x8b71, 0x1347, 0xb4d, 0xb65, 0xb5b, 0xb00, 0xb00, 0x9348, 0xb00,
        0xb00, 0xb00, 0xb00, 0x8b48, 0x4b66, 0x8b65, 0x4b5b, 0xb65, 0x9365, 0xb66, 0xb63, 0x8b66, 0x4b51, 0xb5f, 0xcb76, 0xb60,
        0xb64, 0x4b4f, 0x4b60, 0x8b76, 0x4b76, 0xb61, 0xd376, 0x1362, 0x4b61, 0xb76, 0xcb58, 0x8b51, 0xb00, 0xb00, 0x5746, 0xb5e,
        0xb00, 0xb00, 0xb5e, 0xb46, 0xb00, 0xb00, 0x8b48, 0xb00, 0xb4f, 0xb51, 0xcb76, 0x8b76, 0x5351, 0xb51, 0x8b4f, 0x8b51,
        0x4b76, 0xb76, 0xcb51, 0x8b58, 0xb54, 0xb00, 0x8b66, 0xb00, 0x9348, 0x8b48, 0xb56, 0x4b45, 0xb00, 0xb57, 0xb00, 0xb59,
        0x4b50, 0xb58, 0xcb50, 0x8b50, 0x5758, 0x1751, 0xcb58, 0x8b51, 0xb56, 0x4b56, 0xb65, 0x5756, 0x9348, 0x8b48, 0xb4c, 0xb4b,
        0xb4d, 0xb00, 0x8b54, 0xb00, 0xb4f, 0xb50, 0x8b4f, 0x8b50, 0x4b50, 0xb51, 0xcb58, 0x8b51, 0xb52, 0xb54, 0xb53, 0x9354,
        0x9748, 0x9748, 0x138d, 0x138e, 0x1391, 0x1392, 0x138c, 0x138f, 0x1393, 0x1390, 0x9393, 0x138f, 0x1394, 0x1395, 0x138e, 0x138c,
        0x175d, 0x1399, 0x975d, 0x538f, 0x1397, 0x1398, 0x179a, 0x138c, 0x1399, 0x1766, 0x138f, 0xd75d, 0x538e, 0x538f, 0x1391, 0x1392,
        0x139b, 0x539b, 0x139c, 0x539c, 0x138f, 0x138e, 0x5392, 0x5391, 0x138a, 0x538a, 0x138b, 0x538b, 0xb00, 0xcb5b, 0xb00, 0x8b54,
        0x4b74, 0x13a6, 0xb00, 0x4b48, 0x13a0, 0x13a1, 0x538e, 0x138e, 0xd38e, 0x53a3, 0x13a4, 0xb00, 0x97aa, 0xb00, 0x538e, 0x1399,
        0x13a4, 0xb00, 0x138e, 0xb00, 0xb00, 0x5393, 0xb00, 0x574e, 0x4b7d, 0xb00, 0x8b7d, 0x139f, 0x97aa, 0x13a4, 0x13a9, 0x53a9,
        0x13a5, 0x13a6, 0x93a5, 0xd3a5, 0xd38e, 0x938e, 0x13a4, 0x13aa, 0xb00, 0x13a6, 0xb00, 0x8b5f, 0x139b, 0x13a6, 0x139c, 0x53a2,
        0xb00, 0xb00, 0x138c, 0xb00, 0x9394, 0x139e, 0xb00, 0xb00,
    };

    private static readonly ushort[] kDungMap_Tab21 = { 137, 167, 79 };
    private static readonly ushort[] kDungMap_Tab22 = { 169, 119, 190 };
    private static readonly ushort[] kDungMap_Tab24 = { 0x1f, 0x7f };
    private static readonly ushort[] kDungMap_Tab25 = { 15, 15, 200, 51, 32, 6, 90, 144, 41, 222, 7, 172, 164, 13 };
    private static readonly short[] kDungMap_Tab28 = { -1, -1, 1, 1, 6, 0xff, 0xff, 0xff, 0xfe, 0xf9, 5, 0xff, 0xfd, 6 };

    private static readonly ushort[] kText_Positions = { 0x6125, 0x6244 };
    private static readonly ushort[] kSrmOffsets = { 0, 0x500, 0xa00, 0xf00 };
    private static readonly sbyte[] kText_InitializationData = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0x39, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x1c, 4, 0, 0, 0, 0, 0 };
    private static readonly ushort[] kText_BorderTiles = { 0x28f3, 0x28f4, 0x68f3, 0x28c8, 0x387f, 0x68c8, 0xa8f3, 0xa8f4, 0xe8f3 };
    private static readonly byte[] kText_CommandLengths = { 1, 1, 1, 1, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 1, 1, 1, 1, 1 };
    private static readonly byte[] kVWF_RenderCharacter_setMasks = { 0x80, 0x40, 0x20, 0x10, 8, 4, 2, 1 };
    private static readonly ushort[] kVWF_RenderCharacter_renderPos = { 0, 0x2a0, 0x540 };
    private static readonly ushort[] kVWF_RenderCharacter_linePositions = { 0, 0x40, 0x80 };
    private static readonly ushort[] kVWF_RowPositions = { 0, 2, 4 };
    private static readonly ushort[] kText_WaitDurations = { 31, 63, 94, 125, 156, 188, 219, 250, 281, 313, 344, 375, 406, 438, 469, 500 };   // (PAL versions: their own, VersionTables)

    private static readonly byte[] kOverworldMap_tab1 = {
        0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xe0, 0xdf,
        0xde, 0xdd, 0xdc, 0xdb, 0xda, 0xd8, 0xd7, 0xd6, 0xd5, 0xd4, 0xd3, 0xd2, 0xd1, 0xd0, 0xcf, 0xce,
        0xcd, 0xcc, 0xcb, 0xca, 0xc9, 0xc7, 0xc6, 0xc5, 0xc4, 0xc3, 0xc2, 0xc1, 0xc0, 0xbf, 0xbe, 0xbd,
        0xbc, 0xbb, 0xba, 0xb9, 0xb8, 0xb7, 0xb6, 0xb5, 0xb4, 0xb3, 0xb2, 0xb1, 0xb0, 0xaf, 0xae, 0xad,
        0xac, 0xab, 0xaa, 0xa9, 0xa8, 0xa7, 0xa6, 0xa5, 0xa4, 0xa3, 0xa2, 0xa1, 0xa0, 0x9f, 0x9e, 0x9d,
        0x9c, 0x9b, 0x9b, 0x9a, 0x99, 0x98, 0x97, 0x96, 0x95, 0x94, 0x93, 0x92, 0x91, 0x90, 0x8f, 0x8e,
        0x8d, 0x8c, 0x8b, 0x8b, 0x8a, 0x89, 0x88, 0x87, 0x86, 0x85, 0x84, 0x83, 0x82, 0x81, 0x81, 0x80,
        0x7f, 0x7e, 0x7d, 0x7c, 0x7b, 0x7a, 0x79, 0x79, 0x78, 0x77, 0x76, 0x75, 0x74, 0x73, 0x72, 0x72,
        0x71, 0x70, 0x6f, 0x6e, 0x6d, 0x6c, 0x6c, 0x6b, 0x6a, 0x69, 0x68, 0x67, 0x67, 0x66, 0x65, 0x64,
        0x63, 0x62, 0x62, 0x61, 0x60, 0x5f, 0x5e, 0x5d, 0x5d, 0x5c, 0x5b, 0x5a, 0x59, 0x59, 0x58, 0x57,
        0x56, 0x55, 0x55, 0x54, 0x53, 0x52, 0x51, 0x51, 0x50, 0x4f, 0x4e, 0x4e, 0x4d, 0x4c, 0x4b, 0x4a,
        0x4a, 0x49, 0x48, 0x47, 0x47, 0x46, 0x45, 0x44, 0x44, 0x43, 0x42, 0x41, 0x41, 0x40, 0x3f, 0x3e,
        0x3e, 0x3d, 0x3c, 0x3c, 0x3b, 0x3a, 0x39, 0x39, 0x38, 0x37, 0x36, 0x36, 0x35, 0x34, 0x34, 0x33,
        0x32, 0x32, 0x31, 0x30, 0x2f, 0x2f, 0x2e, 0x2d, 0x2d, 0x2c, 0x2b, 0x2b, 0x2a, 0x29, 0x29, 0x28,
        0x27, 0x27, 0x26, 0x25, 0x25, 0x24, 0x23, 0x23, 0x22, 0x21, 0x21, 0x20, 0x1f, 0x1f, 0x1e, 0x1d,
        0x1d, 0x1c, 0x1c, 0x1b, 0x1a, 0x1a, 0x19, 0x18, 0x18, 0x17, 0x17, 0x16, 0x15, 0x15, 0x14, 0x14,
        0x13, 0x12, 0x12, 0x11, 0x10, 0x10, 0xf, 0xf, 0xe, 0xe, 0xd, 0xc, 0xc, 0xb, 0xb, 0xa,
        9, 9, 8, 8, 7, 7, 6, 5, 5, 4, 4, 3, 3, 2, 1, 1,
        0, 0, 0, 0, 0xff, 0xfe, 0xfe, 0xfd, 0xfc, 0xfc, 0xfb, 0xfb, 0xfa, 0xf9, 0xf9, 0xf8,
        0xf7, 0xf7, 0xf6, 0xf5, 0xf4, 0xf4, 0xf3, 0xf2, 0xf2, 0xf1, 0xf0, 0xef, 0xee, 0xee, 0xed, 0xec,
        0xeb, 0xea, 0xe9, 0xe8, 0xe8, 0xe7, 0xe6, 0xe5, 0xe4, 0xe3, 0xe2, 0xe1, 0xe0,
    };
    private static readonly byte[] kOverworldMapData = { 0x79, 0x6e, 0x6f, 0x6d, 0x7c, 0x6c, 0x7f };
    private static readonly byte[] kBirdTravel_tab1 = { 0x7f, 0x79, 0x6c, 0x6d, 0x6e, 0x6f, 0x7c, 0x7d };
    private static byte[] kBirdTravel_x_lo => VersionTables.Bytes("kBirdTravel_x_lo", kBirdTravel_x_lo_Own);
    private static readonly byte[] kBirdTravel_x_lo_Own = { 0x80, 0xcf, 0x10, 0xb8, 0x30, 0x70, 0x70, 0xf0 };
    private static byte[] kBirdTravel_x_hi => VersionTables.Bytes("kBirdTravel_x_hi", kBirdTravel_x_hi_Own);
    private static readonly byte[] kBirdTravel_x_hi_Own = { 6, 0xc, 2, 8, 0xf, 0, 7, 0xe };
    private static byte[] kBirdTravel_y_lo => VersionTables.Bytes("kBirdTravel_y_lo", kBirdTravel_y_lo_Own);
    private static readonly byte[] kBirdTravel_y_lo_Own = { 0x5b, 0x98, 0xc0, 0x20, 0x50, 0xb0, 0x30, 0x80 };
    private static byte[] kBirdTravel_y_hi => VersionTables.Bytes("kBirdTravel_y_hi", kBirdTravel_y_hi_Own);
    private static readonly byte[] kBirdTravel_y_hi_Own = { 3, 5, 7, 0xb, 0xb, 0xf, 0xf, 0xf };

    /// <summary>port: the flute map's 8 places drawn (world pixels [x, y] each) as the game data has them (the GD Editor's, from its database); null: the game's.</summary>
    public static int[][] FluteIcons;

    /// <summary>port: the game's own place of the flute map's place <paramref name="i"/> (world pixels).</summary>
    public static (int X, int Y) GameFluteIcon(int i) => BirdPlaces.Mark(i) ?? (kBirdTravel_x_hi[i] << 8 | kBirdTravel_x_lo[i], kBirdTravel_y_hi[i] << 8 | kBirdTravel_y_lo[i]);
    private static readonly byte[] kPendantBitMask = { 4, 1, 2 };
    private static readonly byte[] kCrystalBitMask = { 2, 0x40, 8, 0x20, 1, 4, 0x10 };

    private static ushort[] kOwMapCrystal0_x => VersionTables.Words("kOwMapCrystal0_x", kOwMapCrystal0_x_Own);
    private static readonly ushort[] kOwMapCrystal0_x_Own = { 0x7ff, 0x2c0, 0xd00, 0xf31, 0x6d, 0x7e0, 0xf40, 0xf40, 0x8dc };
    private static ushort[] kOwMapCrystal0_y => VersionTables.Words("kOwMapCrystal0_y", kOwMapCrystal0_y_Own);
    private static readonly ushort[] kOwMapCrystal0_y_Own = { 0x730, 0x6a0, 0x710, 0x620, 0x70, 0x640, 0x620, 0x620, 0x30 };
    private static ushort[] kOwMapCrystal1_x => VersionTables.Words("kOwMapCrystal1_x", kOwMapCrystal1_x_Own);
    private static readonly ushort[] kOwMapCrystal1_x_Own = { 0xff00, 0xff00, 0xff00, 0x8d0, 0xff00, 0xff00, 0xff00, 0x82, 0xff00 };
    private static ushort[] kOwMapCrystal1_y => VersionTables.Words("kOwMapCrystal1_y", kOwMapCrystal1_y_Own);
    private static readonly ushort[] kOwMapCrystal1_y_Own = { 0xff00, 0xff00, 0xff00, 0x80, 0xff00, 0xff00, 0xff00, 0xb0, 0xff00 };
    private static ushort[] kOwMapCrystal2_x => VersionTables.Words("kOwMapCrystal2_x", kOwMapCrystal2_x_Own);
    private static readonly ushort[] kOwMapCrystal2_x_Own = { 0xff00, 0xff00, 0xff00, 0x108, 0xff00, 0xff00, 0xff00, 0xf11, 0xff00 };
    private static ushort[] kOwMapCrystal2_y => VersionTables.Words("kOwMapCrystal2_y", kOwMapCrystal2_y_Own);
    private static readonly ushort[] kOwMapCrystal2_y_Own = { 0xff00, 0xff00, 0xff00, 0xd70, 0xff00, 0xff00, 0xff00, 0x103, 0xff00 };
    private static ushort[] kOwMapCrystal3_x => VersionTables.Words("kOwMapCrystal3_x", kOwMapCrystal3_x_Own);
    private static readonly ushort[] kOwMapCrystal3_x_Own = { 0xff00, 0xff00, 0xff00, 0x6d, 0xff00, 0xff00, 0xff00, 0x1d0, 0xff00 };
    private static ushort[] kOwMapCrystal3_y => VersionTables.Words("kOwMapCrystal3_y", kOwMapCrystal3_y_Own);
    private static readonly ushort[] kOwMapCrystal3_y_Own = { 0xff00, 0xff00, 0xff00, 0x70, 0xff00, 0xff00, 0xff00, 0x780, 0xff00 };
    private static ushort[] kOwMapCrystal4_x => VersionTables.Words("kOwMapCrystal4_x", kOwMapCrystal4_x_Own);
    private static readonly ushort[] kOwMapCrystal4_x_Own = { 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0x100, 0xff00 };
    private static ushort[] kOwMapCrystal4_y => VersionTables.Words("kOwMapCrystal4_y", kOwMapCrystal4_y_Own);
    private static readonly ushort[] kOwMapCrystal4_y_Own = { 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xca0, 0xff00 };
    private static ushort[] kOwMapCrystal5_x => VersionTables.Words("kOwMapCrystal5_x", kOwMapCrystal5_x_Own);
    private static readonly ushort[] kOwMapCrystal5_x_Own = { 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xca0, 0xff00 };
    private static ushort[] kOwMapCrystal5_y => VersionTables.Words("kOwMapCrystal5_y", kOwMapCrystal5_y_Own);
    private static readonly ushort[] kOwMapCrystal5_y_Own = { 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xda0, 0xff00 };
    private static ushort[] kOwMapCrystal6_x => VersionTables.Words("kOwMapCrystal6_x", kOwMapCrystal6_x_Own);
    private static readonly ushort[] kOwMapCrystal6_x_Own = { 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0x759, 0xff00 };
    private static ushort[] kOwMapCrystal6_y => VersionTables.Words("kOwMapCrystal6_y", kOwMapCrystal6_y_Own);
    private static readonly ushort[] kOwMapCrystal6_y_Own = { 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xff00, 0xed0, 0xff00 };
    /// <summary>
    /// port: the world map's marks as the game data has them (the GD Editor's, from its database): for each step of the
    /// story (savegame_map_icons_indicator, 0-8) its 7 marks, [x, y, icon] each (world pixels; icon: kOwMapCrystal*_tab's
    /// word, 0 the blinking X; x -1: none); null: the game's.
    /// </summary>
    public static int[][][] MapMarks { get => s_mapMarks; set { s_mapMarks = value; s_marks = value == null ? null : MarksTables(value); } }
    private static int[][][] s_mapMarks;
    private static ushort[][][] s_marks;   // [mark][x, y, tab][step]

    private static ushort[][][] MarksTables(int[][][] m)
    {
        var r = new ushort[7][][];
        for (int c = 0; c < 7; c++)
        {
            r[c] = new ushort[3][] { new ushort[9], new ushort[9], new ushort[9] };
            for (int k = 0; k < 9; k++)
            {
                var e = k < m.Length && m[k] != null && c < m[k].Length ? m[k][c] : null;
                bool none = e == null || e.Length < 3 || e[0] < 0;
                r[c][0][k] = none ? (ushort)0xff00 : (ushort)e[0];
                r[c][1][k] = none ? (ushort)0xff00 : (ushort)e[1];
                r[c][2][k] = none ? (ushort)0 : (ushort)e[2];
            }
        }
        return r;
    }

    /// <summary>port: the game's own marks, as <see cref="MapMarks"/> holds them.</summary>
    public static int[][][] GameMapMarks()
    {
        ushort[][] xs = { kOwMapCrystal0_x, kOwMapCrystal1_x, kOwMapCrystal2_x, kOwMapCrystal3_x, kOwMapCrystal4_x, kOwMapCrystal5_x, kOwMapCrystal6_x };
        ushort[][] ys = { kOwMapCrystal0_y, kOwMapCrystal1_y, kOwMapCrystal2_y, kOwMapCrystal3_y, kOwMapCrystal4_y, kOwMapCrystal5_y, kOwMapCrystal6_y };
        ushort[][] ts = { kOwMapCrystal0_tab, kOwMapCrystal1_tab, kOwMapCrystal2_tab, kOwMapCrystal3_tab, kOwMapCrystal4_tab, kOwMapCrystal5_tab, kOwMapCrystal6_tab };
        var r = new int[9][][];
        for (int k = 0; k < 9; k++)
        {
            r[k] = new int[7][];
            for (int c = 0; c < 7; c++) r[k][c] = sign16(xs[c][k]) ? new[] { -1, -1, 0 } : new int[] { xs[c][k], ys[c][k], ts[c][k] };
        }
        return r;
    }

    private static readonly ushort[] kOwMapCrystal0_tab = { 0, 0, 0, 0x6038, 0x6234, 0x6632, 0x6434, 0x6434, 0x6632 };
    private static readonly ushort[] kOwMapCrystal1_tab = { 0, 0, 0, 0x6032, 0, 0, 0, 0x6434, 0 };
    private static readonly ushort[] kOwMapCrystal2_tab = { 0, 0, 0, 0x6034, 0, 0, 0, 0x6434, 0 };
    private static readonly ushort[] kOwMapCrystal3_tab = { 0, 0, 0, 0x6234, 0, 0, 0, 0x6434, 0 };
    private static readonly ushort[] kOwMapCrystal4_tab = { 0, 0, 0, 0, 0, 0, 0, 0x6434, 0 };
    private static readonly ushort[] kOwMapCrystal5_tab = { 0, 0, 0, 0, 0, 0, 0, 0x6434, 0 };
    private static readonly ushort[] kOwMapCrystal6_tab = { 0, 0, 0, 0, 0, 0, 0, 0x6434, 0 };
    private static readonly byte[] kOwMap_tab2 = { 0x68, 0x69, 0x78, 0x69 };
    private static readonly byte[] kOverworldMap_Table4 = { 0x34, 0x74, 0xf4, 0xb4 };
    private static readonly byte[] kOverworldMap_Timer = { 33, 12 };
    private static readonly short[] kOverworldMap_Table3_C = { 0, 0, 1, 2, -1, -2, 1, 2 };
    private static short[] kOverworldMap_Table3 => VersionTables.Shorts("kOverworldMap_Table3", kOverworldMap_Table3_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly short[] kOverworldMap_Table2 = { 0, 0, 224, 480, -72, -224, 0, 0 };

    private static readonly byte[] kDeath_AnimCtr0 = { 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 5 };
    private static readonly byte[] kDeath_AnimCtr1_C = { 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 3, 3, 0x62 };
    private static byte[] kDeath_AnimCtr1 => VersionTables.Bytes("kDeath_AnimCtr1", kDeath_AnimCtr1_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kDeath_SprFlags = { 0x20, 0x10 };
    private static readonly byte[] kDeath_SprChar0 = { 0xea, 0xec };
    private static readonly byte[] kDeath_SprY0 = { 0x7f, 0x8f, 0x9f };
    public static readonly byte[] kHealthAfterDeath = {
        0x18, 0x18, 0x18, 0x18, 0x18, 0x20, 0x20, 0x28, 0x28, 0x30, 0x30, 0x38, 0x38, 0x38, 0x40, 0x40,
        0x40, 0x48, 0x48, 0x48, 0x50,
    };

    /// <summary>The health Link comes back with (port: no more than he may have, GameFaults.ThreeHeartsAtLeast).</summary>
    internal static byte HealthAfterDeath() => ParallelWorlds.Of123 ? link_health_capacity : link_health_capacity < 0x18 && GameFaults.Corrected(GameFaults.ThreeHeartsAtLeast)
        ? (byte)(link_health_capacity < 0x10 ? 8 : 0x10) : kHealthAfterDeath[link_health_capacity >> 3];

    private static readonly byte[] kLocationMenuStartPos = { 0, 1, 6 };

    private static readonly byte[] kDungMap_Tab38 = { 0x39, 0x3b, 0x3d, 0x3b };
    private static readonly sbyte[] kDungMap_Tab29 = { -9, 8, -9, 8 };
    private static readonly sbyte[] kDungMap_Tab30 = { -8, -8, 9, 9 };
    private static readonly byte[] kDungMap_Tab31 = { 0xf1, 0xb1, 0x71, 0x31 };
    private static readonly byte[] kDungMap_Tab32 = { 0xc, 0xc, 8, 0xa };
    private static readonly byte[] kDungMap_Tab33 = { 187, 171, 155, 139, 123, 107, 91, 75 };
    private static readonly byte[] kDungMap_Tab34 = { 0x1e, 0x1f, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25 };
    private static readonly byte[] kDungMap_Tab35 = { 0, 8 };
    private static readonly byte[] kDungMap_Tab36 = { 0x37, 0x38, 0x38, 0x37 };
    private static readonly short[] kDungMap_Tab37 = { -1, -1, 0x808, 8, 0, 8, 0x808, 8, 0x808, 0x800, 0x404, 0x808, 8, 8 };
    private static readonly short[] kDungMap_Tab39_C = { -4, 4 };
    private static short[] kDungMap_Tab39 => VersionTables.Shorts("kDungMap_Tab39", kDungMap_Tab39_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly short[] kDungMap_Tab40_C = { 4, -4 };
    private static short[] kDungMap_Tab40 => VersionTables.Shorts("kDungMap_Tab40", kDungMap_Tab40_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly short[] kDungMap_Tab26 = { 0x60, -0x60 };

    private static readonly byte[] kPrayingScene_Delays = { 22, 22, 22, 64, 1 };
    private static readonly byte[] kPrayingScene_Tab1 = {
        0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xfe, 0xfe, 0xfe, 0xfe,
        0xfd, 0xfd, 0xfd, 0xfd, 0xfc, 0xfc, 0xfc, 0xfb, 0xfb, 0xfb, 0xfa, 0xfa, 0xf9, 0xf9, 0xf8, 0xf8,
        0xf7, 0xf7, 0xf6, 0xf6, 0xf5, 0xf5, 0xf4, 0xf3, 0xf3, 0xf2, 0xf1, 0xf1, 0xf0, 0xef, 0xee, 0xee,
        0xed, 0xec, 0xeb, 0xea, 0xe9, 0xe9, 0xe8, 0xe7, 0xe6, 0xe5, 0xe4, 0xe3, 0xe2, 0xe1, 0xdf, 0xde,
        0xdd, 0xdc, 0xdb, 0xda, 0xd8, 0xd7, 0xd6, 0xd5, 0xd3, 0xd2, 0xd0, 0xcf, 0xcd, 0xcc, 0xca, 0xc9,
        0xc7, 0xc6, 0xc4, 0xc2, 0xc1, 0xbf, 0xbd, 0xbb, 0xb9, 0xb7, 0xb6, 0xb4, 0xb1, 0xaf, 0xad, 0xab,
        0xa9, 0xa7, 0xa4, 0xa2, 0x9f, 0x9d, 0x9a, 0x97, 0x95, 0x92, 0x8f, 0x8c, 0x89, 0x86, 0x82, 0x7f,
        0x7b, 0x78, 0x74, 0x70, 0x6c, 0x67, 0x63, 0x5e, 0x59, 0x53, 0x4d, 0x46, 0x3f, 0x37, 0x2d, 0x1f,
        0,
    };
    private static readonly byte[] kPrayingScene_Tab0 = {
        0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xfe, 0xfe, 0xfd, 0xfd, 0xfc, 0xfc, 0xfb, 0xfa, 0xf9, 0xf8,
        0xf7, 0xf6, 0xf5, 0xf4, 0xf3, 0xf1, 0xf0, 0xee, 0xed, 0xeb, 0xe9, 0xe8, 0xe6, 0xe4, 0xe2, 0xdf,
        0xdd, 0xdb, 0xd8, 0xd6, 0xd3, 0xd0, 0xcd, 0xca, 0xc7, 0xc4, 0xc1, 0xbd, 0xb9, 0xb6, 0xb1, 0xad,
        0xa9, 0xa4, 0x9f, 0x9a, 0x95, 0x8f, 0x89, 0x82, 0x7b, 0x74, 0x6c, 0x63, 0x59, 0x4d, 0x3f, 0x2d,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0,
    };

    private static readonly byte[] kGameOverText_Tab1 = { 0x40, 0x50, 0x60, 0x70, 0x88, 0x98, 0xa8, 0x40 };
    private static readonly byte[] kGameOverText_Tab2 = { 0x58, 0x60, 0x68, 0x70, 0x88, 0x90, 0x98, 0xa0 };

    // ========== Text command constants ==========
    private const int kTextCommandStart_US = 0x67;
    private static int kTextDictBase => DialogueAlphabets.RomEuropeanCodes ? DialogueAlphabets.RomEuropeanDictionaryStart : 0x88;

    /// <summary>The European versions' own commands (DialogueAlphabets.RomEuropeanCommands) as the C's.</summary>
    private static readonly int[] kTextCmd_RomEuropean =
    {
        kTextCmd_Selchg, kTextCmd_Choose3, kTextCmd_Choose2, kTextCmd_Scroll, kTextCmd_1, kTextCmd_2, kTextCmd_3,
        kTextCmd_Color, kTextCmd_Wait, kTextCmd_Sound, kTextCmd_Speed, kTextCmd_Mark, kTextCmd_Mark2, kTextCmd_Clear,
        kTextCmd_Waitkey, kTextCmd_EndMessage, kTextCmd_NextPic, kTextCmd_Choose, kTextCmd_Item, kTextCmd_Name,
        kTextCmd_Window, kTextCmd_Number, kTextCmd_Position, kTextCmd_ScrollSpd,
    };
    private const int kTextCmd_NextPic = 0;
    private const int kTextCmd_Choose = 1;
    private const int kTextCmd_Item = 2;
    private const int kTextCmd_Name = 3;
    private const int kTextCmd_Window = 4;
    private const int kTextCmd_Number = 5;
    private const int kTextCmd_Position = 6;
    private const int kTextCmd_ScrollSpd = 7;
    private const int kTextCmd_Selchg = 8;
    private const int kTextCmd_Choose3 = 10;
    private const int kTextCmd_Choose2 = 11;
    private const int kTextCmd_Scroll = 12;
    private const int kTextCmd_1 = 13;
    private const int kTextCmd_2 = 14;
    private const int kTextCmd_3 = 15;
    private const int kTextCmd_Color = 16;
    private const int kTextCmd_Wait = 17;
    private const int kTextCmd_Sound = 18;
    private const int kTextCmd_Speed = 19;
    private const int kTextCmd_Mark = 20;
    private const int kTextCmd_Mark2 = 21;
    private const int kTextCmd_Clear = 22;
    private const int kTextCmd_Waitkey = 23;
    private const int kTextCmd_EndMessage = 24;
    private const int kTextCmd_IsLetter = 25;

    private static bool TEXTCMD_MULTIBYTE(uint a) => (a & 1) != 0;
    private static int TEXTCMD_CMD(uint a) => (int)((a >> 1) & 0x1f);
    private static int TEXTCMD_PARAM(uint a) => (int)(a >> 6);
    private static uint TEXTCMD_MK(int c, int x, int m) => (uint)((c << 6) | (x << 1) | m);

    // ========== Dungeon map floor layout helpers ==========
    private static MemBlk GetDungmapFloorLayout()
    {
        // C: kDungMap_FloorLayout(cur_palace_index_x2 >> 1).ptr  (index with .offset)
        return Assets.kDungMap_FloorLayout(cur_palace_index_x2 >> 1);
    }

    private static byte GetOtherDungmapInfo(int count)
    {
        // C: kDungMap_Tiles(cur_palace_index_x2 >> 1).ptr[count]
        MemBlk blk = Assets.kDungMap_Tiles(cur_palace_index_x2 >> 1);
        return blk.ptr[blk.offset + count];
    }

    // ========== Public entry points ==========

    public static void Module0E_Interface()
    {
        bool skip_run = false;
        if (player_is_indoors != 0)
        {
            if (submodule_index == 3)
                skip_run = GameCode.Has(CodeDifference.DungeonMapRunsGameFromStep7)
                    ? overworld_map_state != 0 && overworld_map_state < 7
                    : overworld_map_state != 0 && overworld_map_state != 7;
            else
                Dungeon_PushBlock_Handler();
        }
        else
        {
            skip_run = ((submodule_index == 7 || submodule_index == 10) && overworld_map_state != 0);
        }
        if (!skip_run)
        {
            Sprite.Sprite_Main();
            LinkOam_Main();
            if (Partners.EachPlays) Partners.DrawOthers(PlayerOam.DrawPartner);   // port: several players on one computer
            if (player_is_indoors == 0)
                OverworldOverlay_HandleRain();
            Hud.Hud_RefillLogic();
            if (submodule_index != 2)
                OrientLampLightCone();
        }
        RunInterface();
        BG2HOFS_copy = (ushort)(BG2HOFS_copy2 + bg1_x_offset);
        BG2VOFS_copy = (ushort)(BG2VOFS_copy2 + bg1_y_offset);
        BG1HOFS_copy = (ushort)(BG1HOFS_copy2 + bg1_x_offset);
        BG1VOFS_copy = (ushort)(BG1VOFS_copy2 + bg1_y_offset);
    }

    private static readonly Action[] kMessagingSubmodules = {
        Module_Messaging_0, Hud.Hud_Module_Run, RenderText, Module0E_03_DungeonMap,
        Module0E_04_RedPotion, Module0E_05_DesertPrayer, Module_Messaging_6,
        Messaging_OverworldMap, Module0E_08_GreenPotion, Module0E_09_BluePotion,
        Module0E_0A_FluteMenu, Module0E_0B_SaveMenu,
        Hud.Hud_ItemLine,   // port: not in the C, the items in a line (Hud.kItemLine)
    };

    private static void Module_Messaging_0() { GameLog.LogError("[MSG] Module_Messaging_0 reached (assert in C)"); }
    private static void Module_Messaging_6() { GameLog.LogError("[MSG] Module_Messaging_6 reached (assert in C)"); }

    private static void RunInterface()
    {
        // port: a mod skips this text (Game.Events.Text.Opening): as if it closed at once, a question getting its answer
        if (submodule_index == 2 && messaging_module == 0 && GameHost.Story.AnswerBeforeText(dialogue_message_index) is var answer && answer >= 0)
        {
            choice_in_multiselect_box = (byte)answer;
            submodule_index = 0;
            main_module_index = saved_module_for_menu;
            return;
        }
        kMessagingSubmodules[submodule_index]();
    }

    // ========== Desert Prayer ==========

    public static void Module0E_05_DesertPrayer()
    {
        switch (subsubmodule_index)
        {
            case 0: Dungeon.ResetTransitionPropsAndAdvance_ResetInterface(); break;
            case 1: ApplyPaletteFilter_bounce(); break;
            case 2:
                DesertPrayer_InitializeIrisHDMA();
                Ram.g_ram[0xC007] = (byte)(mosaic_target_level - 1); // BYTE(palette_filter_countdown)
                mosaic_target_level = 0;
                Ram.g_ram[0xC009] = 2; // BYTE(darkening_or_lightening_screen)
                break;
            case 3:
                ApplyPaletteFilter_bounce();
                goto case 4;
            case 4:
                DesertPrayer_BuildIrisHDMATable();
                break;
        }
    }

    // ========== Potion modules ==========

    // port: a potion that refills less (Game.ItemFunctions): the health / magic it stops at, set as it is drunk
    private static int s_potionHealthTo = -1, s_potionMagicTo = -1;

    private static bool Potion_RefillHealth()
    {
        if (GameHost.Items.PotionHealth >= 0xa0)
            return Hud.Hud_RefillHealth();
        if (s_potionHealthTo < 0)
            s_potionHealthTo = Math.Min(link_health_capacity, link_health_current + GameHost.Items.PotionHealth);
        if (link_health_current < s_potionHealthTo)
        {
            link_hearts_filler = 160;
            return false;
        }
        link_hearts_filler = 0;
        return is_doing_heart_animation == 0;
    }

    private static bool Potion_RefillMagic()
    {
        if (GameHost.Items.PotionMagic >= 0x80)
            return Hud.Hud_RefillMagicPower();
        if (s_potionMagicTo < 0)
            s_potionMagicTo = Math.Min(0x80, link_magic_power + GameHost.Items.PotionMagic);
        if (link_magic_power < s_potionMagicTo)
        {
            link_magic_filler = 0x80;
            return false;
        }
        link_magic_filler = 0;
        return true;
    }

    private static void Module0E_04_RedPotion()
    {
        if (Potion_RefillHealth())
        {
            s_potionHealthTo = s_potionMagicTo = -1;
            button_mask_b_y &= unchecked((byte)~0x40);
            flag_update_hud_in_nmi++;
            submodule_index = 0;
            main_module_index = saved_module_for_menu;
        }
    }

    private static void Module0E_08_GreenPotion()
    {
        if (Potion_RefillMagic())
        {
            s_potionHealthTo = s_potionMagicTo = -1;
            button_mask_b_y &= unchecked((byte)~0x40);
            flag_update_hud_in_nmi++;
            submodule_index = 0;
            main_module_index = saved_module_for_menu;
        }
    }

    private static void Module0E_09_BluePotion()
    {
        if (Potion_RefillHealth())
            submodule_index = 8;
        if (Potion_RefillMagic())
            submodule_index = 4;
    }

    // ========== Save Menu ==========

    private static void Module0E_0B_SaveMenu()
    {
        if (player_is_indoors == 0)
            Overworld_DwDeathMountainPaletteAnimation();
        RenderText();
        flag_update_hud_in_nmi = 0;
        nmi_disable_core_updates = 0;
        if (subsubmodule_index < 3)
            subsubmodule_index++;
        else
            nmi_load_bg_from_vram = 0;
        if (submodule_index == 0)
        {
            subsubmodule_index = 0;
            nmi_load_bg_from_vram = 1;
            if (choice_in_multiselect_box != 0)
            {
                sound_effect_ambient = 15;
                main_module_index = 23;
                submodule_index = 1;
                Set_index_of_changable_dungeon_objs(0, 0);
                Set_index_of_changable_dungeon_objs(1, 0);
            }
            else
            {
                choice_in_multiselect_box = choice_in_multiselect_box_bak;
            }
        }
    }

    // ========== Spawn Select ==========

    public static void Module1B_SpawnSelect()
    {
        if (GameHost.Story.HasSpawnBox)
        {
            // port: four places (Game.Story.SetSpawnMenu): the mods' four-line box picks
            int c = GameHost.Story.ChooseSpawn();
            if (c < 0)
                return;
            choice_in_multiselect_box = (byte)c;
        }
        else
        {
            RenderText();
            if (submodule_index != 0)
                return;
        }
        nmi_load_bg_from_vram = 0;
        EnableForceBlank();
        EraseTileMaps_normal();
        if (GameHost.Doors.StartsAtExit(choice_in_multiselect_box))
        {
            // port: a mod starts this place outside its room's exit (z3randomizer's AllowStartFromExit)
            int point = (GameHost.Story.SpawnMenu ?? kLocationMenuStartPos)[choice_in_multiselect_box];
            dungeon_room_index = Assets.GetAssetU16(Assets.kStartingPoint_rooms_idx, point);
            main_module_index = 8;
            submodule_index = 0;
            subsubmodule_index = 0;
            Ram.g_ram[0x10A] = Ram.g_ram[0x10B] = 0;   // (death_var5)
            Ram.g_ram[0x4AA] = Ram.g_ram[0x4AB] = 0;   // (death_var4)
            Hud.Hud_SearchForEquippedItem();
            Hud.Hud_Rebuild();
            Hud.Hud_UpdateEquippedItem();
            return;
        }
        byte bak = which_starting_point;
        which_starting_point = (GameHost.Story.SpawnMenu ?? kLocationMenuStartPos)[choice_in_multiselect_box];
        subsubmodule_index = 0;
        LoadDungeonRoomRebuildHUD();
        which_starting_point = bak;
    }

    // ========== Save Game File ==========

    public static void SaveGameFile()
    {
        GameHost.Events.OnFileWriting(true);   // port: what mods lend Link is not written
        int offs = ((srm_var1 >> 1) - 1) * 0x500;
        Array.Copy(Ram.g_ram, save_dung_info_offset, Env.sram, offs, 0x500);
        Array.Copy(Ram.g_ram, save_dung_info_offset, Env.sram, offs + 0xf00, 0x500);
        ushort t = 0x5a5a;
        for (int i = 0; i < 0x4fe; i += 2)
            t -= BitConverter.ToUInt16(Ram.g_ram, save_dung_info_offset + i);
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(save_dung_info_offset + 0x4fe), t); // word_7EF4FE
        BitConverter.TryWriteBytes(Env.sram.AsSpan(offs + 0x4fe), t);
        BitConverter.TryWriteBytes(Env.sram.AsSpan(offs + 0x4fe + 0xf00), t);
        ZeldaWriteSram();
        GameHost.Events.OnFileSaved(srm_var1 >> 1);   // port: mods save their data of this game file
        GameHost.Events.OnFileWriting(false);
    }

    public static void TransferMode7Characters()
    {
        ushort[] dst = Env.vram;
        byte[] src = Assets.GetOverworldMapGfx();
        for (int i = 0; i != 0x4000; i++)
            dst[i] = (ushort)((dst[i] & 0xff) | src[i] << 8);  // HIBYTE(dst[i]) = src[i]
    }

    // ========== Game Over ==========

    public static void Module12_GameOver()
    {
        kModule_Death[submodule_index]();
        if (submodule_index != 9)
            LinkOam_Main();
    }

    private static readonly Action[] kModule_Death = {
        GameOver_AdvanceImmediately, Death_Func1, GameOver_DelayBeforeIris, GameOver_IrisWipe,
        Death_Func4, GameOver_SplatAndFade, Death_Func6, Animate_GAMEOVER_Letters_bounce,
        GameOver_Finalize_GAMEOVR, GameOver_SaveAndOrContinue, GameOver_InitializeRevivalFairy,
        RevivalFairy_Main_bounce, GameOver_RiseALittle, GameOver_Restore0D, GameOver_Restore0E,
        GameOver_ResituateLink,
    };

    private static void GameOver_AdvanceImmediately() { submodule_index++; Death_Func1(); }

    private static void Death_Func1()
    {
        music_unk1_death = music_unk1;
        sound_effect_ambient_last_death = sound_effect_ambient_last;
        music_control = 241;
        sound_effect_ambient = 5;
        overworld_map_state = 5;
        link_on_conveyor_belt = 0;
        byte_7E0322 = 0;
        link_cape_mode = 0;
        mapbak_bg1_x_offset = palette_filter_countdown;
        mapbak_bg1_y_offset = darkening_or_lightening_screen;
        Array.Copy(Ram.g_ram, Ram.aux_palette_buffer_offset, Ram.g_ram, Ram.mapbak_palette_offset, 256);
        Array.Clear(Ram.g_ram, Ram.aux_palette_buffer_offset + 32 * 2, 192);
        palette_filter_countdown = 0;
        darkening_or_lightening_screen = 0;
        bg1_x_offset = 0;
        bg1_y_offset = 0;
        mapbak_CGWSEL = WORD(Ram.g_ram, 0x99); // WORD(CGWSEL_copy)
        some_menu_ctr = 32;
        hud_floor_changed_timer = 0;
        Hud_FloorIndicator();
        flag_update_hud_in_nmi++;
        sound_effect_ambient = 5;
        submodule_index++;
    }

    private static void GameOver_DelayBeforeIris()
    {
        if (--some_menu_ctr != 0) return;
        Death_InitializeGameOverLetters();
        IrisSpotlight_close();
        WOBJSEL_copy = 0x30;
        W34SEL_copy = 0;
        submodule_index++;
    }

    private static void GameOver_IrisWipe()
    {
        PaletteFilter_RestoreBGSubstractiveStrict();
        Set_main_palette_buffer(0, Get_main_palette_buffer(32));
        byte bak = main_module_index;
        IrisSpotlight_ConfigureTable();
        main_module_index = bak;
        if (submodule_index != 0) return;
        for (int i = 0; i < 16; i++)
        {
            Set_main_palette_buffer(0x20 + i, 0x18);
            Set_main_palette_buffer(0x30 + i, 0x18);
            Set_main_palette_buffer(0x40 + i, 0x18);
            Set_main_palette_buffer(0x50 + i, 0x18);
            Set_main_palette_buffer(0x60 + i, 0x18);
            Set_main_palette_buffer(0x70 + i, 0x18);
        }
        Set_main_palette_buffer(0, 0x18);
        Set_main_palette_buffer(32, 0x18);
        LoadGfx.IrisSpotlight_ResetTable();
        COLDATA_copy0 = 32;
        COLDATA_copy1 = 64;
        COLDATA_copy2 = 128;
        W12SEL_copy = 0;
        W34SEL_copy = 0;
        WOBJSEL_copy = 0;
        submodule_index = 4;
        flag_update_cgram_in_nmi++;
        INIDISP_copy = 15;
        TM_copy = 20;
        TS_copy = 0;
        CGADSUB_copy = 32;
        some_menu_ctr = 64;
        Ram.g_ram[0xC007] = 0; // BYTE(palette_filter_countdown)
        Ram.g_ram[0xC009] = 0; // BYTE(darkening_or_lightening_screen)
        Death_PrepFaint();
    }

    private static void GameOver_SplatAndFade()
    {
        if (some_menu_ctr != 0) { some_menu_ctr--; return; }
        PaletteFilter_RestoreBGSubstractiveStrict();
        Set_main_palette_buffer(0, Get_main_palette_buffer(32));
        if (Ram.g_ram[0xC009] != 0xff) return; // BYTE(darkening_or_lightening_screen)
        mosaic_level = 0;
        mosaic_inc_or_dec = 0;
        MOSAIC_copy = 3;
        for (int i = 0; i != 4; i++)
        {
            if (Get_link_bottle_info(i) == 6 && GameHost.Player.FairyRevives(i))   // port: mods
            {
                Set_link_bottle_info(i, 2);
                some_menu_ctr = 12;
                load_chr_halfslot_even_odd = 15;
                Graphics_LoadChrHalfSlot();
                load_chr_halfslot_even_odd = 0;
                submodule_index = 10;
                return;
            }
        }
        Set_index_of_changable_dungeon_objs(0, 0);
        Set_index_of_changable_dungeon_objs(1, 0);
        if (JapaneseText.On) JapaneseText.DecompressFontGFX();   // Japan 1.0: the font sheet NMI 0x16 uploads (09:F430)
        nmi_subroutine_index = 22;
        nmi_disable_core_updates = 22;
        submodule_index++;
    }

    private static void Death_Func6()
    {
        some_menu_ctr = 12;
        load_chr_halfslot_even_odd = 15;
        Graphics_LoadChrHalfSlot();
        load_chr_halfslot_even_odd = 0;
        palette_sp6r_indoors = 5;
        overworld_palette_aux_or_main = 0x200;
        Palette_Load_SpriteEnvironment_Dungeon();
        if (!GameCode.Has(CodeDifference.GameOverKeepsSpritePalette))
            Palette_Load_SpriteMain();
        flag_update_cgram_in_nmi++;
        submodule_index++;
        Death_PlayerSwoon();
    }

    private static void Death_Func4() { Death_PlayerSwoon(); }
    private static void Animate_GAMEOVER_Letters_bounce() { Animate_GAMEOVER_Letters(); }

    private static void GameOver_Finalize_GAMEOVR()
    {
        Animate_GAMEOVER_Letters();
        byte bak1 = main_module_index;
        byte bak2 = submodule_index;
        messaging_module = 2;
        RenderText();
        submodule_index = (byte)(bak2 + 1);
        main_module_index = bak1;
        some_menu_ctr = 2;
        music_control = 11;
    }

    private static void GameOver_DoInc()
    {
        if (++subsubmodule_index >= 3)
            subsubmodule_index = 0;
    }

    private static void GameOver_SaveAndOrContinue()
    {
        GameOver_AnimateChoiceFairy();
        if (ancilla_type[0] != 0)
            Animate_GAMEOVER_Letters();
        if ((filtered_joypad_H & 0x20) != 0)
        {
            GameOver_DoInc();
            some_menu_ctr = 12;
            sound_effect_2 = 32;
        }
        else if (--some_menu_ctr == 0)
        {
            some_menu_ctr = 1;
            if ((joypad1H_last & 12) != 0)
            {
                if ((joypad1H_last & 4) != 0)
                {
                    GameOver_DoInc();
                }
                else
                {
                    if (sign8(--subsubmodule_index))
                        subsubmodule_index = 2;
                }
                some_menu_ctr = 12;
                sound_effect_2 = 32;
            }
        }
        if (((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xd0) == 0)
            return;
        sound_effect_1 = 44;
        Death_Func15(subsubmodule_index != 2);
    }

    public static void Death_Func15(bool count_as_death)
    {
        music_control = 0xf1;
        if (player_is_indoors != 0)
            Dungeon.Dungeon_FlagRoomData_Quadrants();
        AdjustLinkBunnyStatus();
        if (!GameHost.StoryAnswer(GameHost.kStoryDarkWorldRespawn, sram_progress_indicator >= 3))
        {
            savegame_is_darkworld = 0;
            if (!GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0))
                ForceNonbunnyStatus();
        }
        if (RoomStore.Here == 0)
            player_is_indoors = 0;
        Player.ResetSomeThingsAfterDeath((byte)dungeon_room_index);
        if (follower_indicator == 6 || follower_indicator == 9 || follower_indicator == 10 || follower_indicator == 13)
            follower_indicator = 0;
        death_var4 = link_health_current = HealthAfterDeath();
        if (Partners.On) Partners.AllWith(link_health_current);   // port: several players
        byte i = (byte)cur_palace_index_x2;
        if (DungeonStore.IsMod(i))
            DungeonStore.SetKeys(i, link_num_keys);   // port: a mod's dungeon
        else if (i != 0xff)
            Set_link_keys_earned_per_dungeon(((i == 2 ? 0 : i)) >> 1, link_num_keys);
        Sprite.Sprite_ResetAll();
        if (death_var2 == 0xffff && !(ParallelWorlds.Of123 && subsubmodule_index == 2) && (((enhanced_features0 & Features.kFeatures0_MiscBugFixes) == 0) || count_as_death))
            death_save_counter++;
        death_var5++;
        if (subsubmodule_index != 1)
        {
            if (player_is_indoors == 0)
            {
                // outdoors path
                if (savegame_is_darkworld != 0)
                    dungeon_room_index = 32;
            }
            else if (follower_indicator == 1 && GameCode.Has(CodeDifference.DeathWithZeldaChangesNothing))
            {
                // (Zelda as follower: Link comes back where he was, as he was)
            }
            else if (follower_indicator != 1 && (byte)cur_palace_index_x2 != 255)
            {
                death_var4 = 0;
            }
            else
            {
                if (!GameCode.Has(CodeDifference.DeathKeepsSongQueue))
                    queued_music_control = 0;
                player_is_indoors = 0;
                if (savegame_is_darkworld != 0)
                    dungeon_room_index = 32;
            }
            if (GameHost.StoryAnswer(GameHost.kStorySaveOnDeath, sram_progress_indicator != 0 || ParallelWorlds.Of123))   // (09:F5D8)
            {
                if (subsubmodule_index == 0)
                    SaveGameFile();
                main_module_index = 5;
                submodule_index = 0;
                nmi_load_bg_from_vram = 0;
            }
            else
            {
                byte slot = (byte)srm_var1;
                int srmoffs = kSrmOffsets[(slot >> 1) - 1];
                BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0), (ushort)srmoffs);
                death_var5 = 0;
                CopySaveToWRAM();
            }
        }
        else
        {
            if (GameHost.StoryAnswer(GameHost.kStorySaveOnDeath, sram_progress_indicator != 0 || ParallelWorlds.Of123))
                SaveGameFile();
            TM_copy = 16;
            player_is_indoors = 0;
            Attract.Death_Func31();
            death_var4 = 0;
            death_var5 = 0;
            queued_music_control = 0;
            BG1HOFS_copy2 = 0; BG2HOFS_copy2 = 0; BG3HOFS_copy2 = 0;
            BG1VOFS_copy2 = 0; BG2VOFS_copy2 = 0; BG3VOFS_copy2 = 0;
            BG1HOFS_copy = 0; BG2HOFS_copy = 0;
            BG1VOFS_copy = 0; BG2VOFS_copy = 0;
            Array.Clear(Ram.g_ram, save_dung_info_offset, 256 * 5);
            flag_which_music_type = 0;
            LoadOverworldSongs();
        }
    }

    private static void GameOver_AnimateChoiceFairy()  // 89f67a
    {
        if (GameCode.Has(CodeDifference.GameOverFairyFurtherRight))
        {
            GameOver_DrawChoiceFairyFurtherRight();
            return;
        }
        var (x, flags) = MirrorWorld.Readable(0x34, 16, 0x78);   // port
        Oam.SetOamPlain(Oam.oam_buf + 0x14 * 4, (byte)x, kDeath_SprY0[subsubmodule_index], kDeath_SprChar0[frame_counter >> 3 & 1], flags, 2);
    }

    private static void GameOver_InitializeRevivalFairy()
    {
        ConfigureRevivalAncillae();
        link_hearts_filler = 56;
        submodule_index += 1;
        overworld_map_state = 0;
    }

    private static void RevivalFairy_Main_bounce() { RevivalFairy_Main(); }

    private static void GameOver_RiseALittle()
    {
        if (link_hearts_filler == 0)
        {
            Array.Copy(Ram.g_ram, Ram.mapbak_palette_offset, Ram.g_ram, Ram.aux_palette_buffer_offset, 256);
            Array.Clear(Ram.g_ram, Ram.main_palette_buffer_offset + 32 * 2, 192);
            Set_main_palette_buffer(0, 0);
            palette_filter_countdown = 0;
            darkening_or_lightening_screen = 2;
            BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x99), mapbak_CGWSEL); // WORD(CGWSEL_copy)
            submodule_index++;
        }
        RevivalFairy_Main();
        Hud.Hud_RefillLogic();
    }

    private static void GameOver_Restore0D()
    {
        if (is_doing_heart_animation == 0)
        {
            load_chr_halfslot_even_odd = 1;
            Graphics_LoadChrHalfSlot();
            Dungeon_ApproachFixedColor_variable(overworld_fixed_color_plusminus);
            submodule_index++;
        }
        RevivalFairy_Main();
        Hud.Hud_RefillLogic();
    }

    private static void GameOver_Restore0E()
    {
        Graphics_LoadChrHalfSlot();
        TS_copy = mapbak_TS;
        submodule_index++;
    }

    private static void GameOver_ResituateLink()
    {
        PaletteFilter_RestoreBGAdditiveStrict();
        Set_main_palette_buffer(0, Get_main_palette_buffer(32));
        if (Ram.g_ram[0xC007] != 32) return; // BYTE(palette_filter_countdown)
        if (player_is_indoors == 0)
            Overworld_SetFixedColAndScroll();
        TS_copy = mapbak_TS;
        main_module_index = saved_module_for_menu;
        submodule_index = 0;
        countdown_for_blink = 144;
        music_control = music_unk1_death;
        sound_effect_ambient = sound_effect_ambient_last_death;
        palette_filter_countdown = mapbak_bg1_x_offset;
        darkening_or_lightening_screen = mapbak_bg1_y_offset;
    }

    // ========== GAME OVER Letters Animation ==========

    private static void Animate_GAMEOVER_Letters()
    {
        switch (ancilla_type[0])
        {
            case 0: submodule_index++; break;
            case 1: GameOverText_SweepLeft(); break;
            case 2: GameOverText_UnfurlRight(); break;
            case 3: GameOverText_Draw(); break;
        }
    }

    private static void GameOverText_SweepLeft()
    {
        int k = flag_for_boomerang_in_place;
        cur_object_index = (byte)k;
        ancilla_x_vel[k] = 0x80;
        Ancilla.Ancilla_MoveX(k);
        if (Ancilla.Ancilla_GetX(k) < kGameOverText_Tab1[k])
        {
            ancilla_x_lo[k] = kGameOverText_Tab1[k];
            flag_for_boomerang_in_place = (byte)(++k);
            if (k == 8)
            {
                flag_for_boomerang_in_place = 7;
                ancilla_type[0]++;
                hookshot_effect_index = 0;
                sound_effect_2 = 38;
                GameOverText_Draw();
                return;
            }
        }
        if (k == 7)
        {
            int j = 6;
            while (j != hookshot_effect_index)
                ancilla_x_lo[j--] = ancilla_x_lo[k];
            if (Ancilla.Ancilla_GetX(k) < kGameOverText_Tab1[hookshot_effect_index])
                hookshot_effect_index--;
        }
        GameOverText_Draw();
    }

    private static void GameOverText_UnfurlRight()
    {
        int k = flag_for_boomerang_in_place;
        cur_object_index = (byte)k;
        ancilla_x_vel[k] = 0x60;
        Ancilla.Ancilla_MoveX(k);
        int j = hookshot_effect_index;
        if (ancilla_x_lo[k] >= kGameOverText_Tab2[j])
        {
            ancilla_x_lo[j] = kGameOverText_Tab2[j];
            if (++hookshot_effect_index == 8)
            {
                submodule_index++;
                ancilla_type[0]++;
                GameOverText_Draw();
                return;
            }
        }
        int end = hookshot_effect_index - 1;
        k = flag_for_boomerang_in_place;
        j = k;
        do
        {
            ancilla_x_lo[j] = ancilla_x_lo[k];
        } while (--j != end);
        GameOverText_Draw();
    }

    // ========== Desert Prayer HDMA ==========

    private static void CleanUpAndPrepDesertPrayerHDMA()
    {
        HdmaSetup(0, 0x2c80c, 0x41, 0, unchecked((byte)Snes.SnesRegs.WH0), 0);
        W12SEL_copy = 0x33;
        W34SEL_copy = 3;
        WOBJSEL_copy = 0x33;
        TMW_copy = TM_copy;
        TSW_copy = TS_copy;
        HDMAEN_copy = 0x80;
        for (int i = 0; i < 240; i++)
            Set_hdma_table_dynamic(i, 0);
    }

    private static void DesertPrayer_InitializeIrisHDMA()
    {
        CleanUpAndPrepDesertPrayerHDMA();
        spotlight_var1 = 0x26;
        Ram.g_ram[0x67E] = 0; // BYTE(spotlight_var2)
        DesertPrayer_BuildIrisHDMATable();
        subsubmodule_index++;
    }

    private static void DesertPrayer_BuildIrisHDMATable()
    {
        ushort r14 = (ushort)(link_y_coord - BG2VOFS_copy2 + 12);
        spotlight_y_lower = (ushort)(r14 - spotlight_var1);
        ushort r4 = sign16(spotlight_y_lower) ? spotlight_y_lower : (ushort)0;
        ushort k;
        spotlight_y_upper = (ushort)(spotlight_y_lower + spotlight_var1 * 2);
        spotlight_var3 = (ushort)(link_x_coord - BG2HOFS_copy2 + 8);
        spotlight_var4 = 1;
        do
        {
            ushort r0 = 0x100, r2 = 0x100;
            if (!(sign16(spotlight_y_lower) || (r4 >= spotlight_y_lower && r4 < spotlight_y_upper)))
            {
                k = (ushort)(r4 - 1);
            }
            else if (spotlight_var1 < spotlight_var4)
            {
                spotlight_var4 = 1;
                spotlight_y_lower = 0;
                r4 = spotlight_y_upper;
                if (r4 >= 225) break;
                k = (ushort)(r4 - 1);
            }
            else
            {
                Pair16U pair = DesertHDMA_CalculateIrisShapeLine();
                if (pair.a == 0)
                {
                    spotlight_y_lower = 0;
                }
                else
                {
                    r2 = (ushort)(spotlight_var3 + pair.b);
                    r0 = (ushort)(spotlight_var3 - pair.b);
                }
                k = (ushort)(r14 - (byte)spotlight_var4 - 1);
            }
            byte t6 = (r0 < 256) ? (byte)r0 : (r0 < 512) ? (byte)255 : (byte)0;
            byte t7 = (r2 < 256) ? (byte)r2 : (byte)255;
            ushort r6 = (ushort)(t7 << 8 | t6);
            if (k < 240)
                Set_hdma_table_dynamic(k, (ushort)((r6 == 0xffff) ? 0xff : r6));
            if (sign16(spotlight_y_lower) || (r4 >= spotlight_y_lower && r4 < spotlight_y_upper))
            {
                k = (ushort)((byte)spotlight_var4 - 2 + r14);
                if (k < 240)
                    Set_hdma_table_dynamic(k, (ushort)((r6 == 0xffff) ? 0xff : r6));
                spotlight_var4++;
            }
            r4++;
        } while (sign16(r4) || r4 < 225);

        if (subsubmodule_index != 4) return;
        if (Ram.g_ram[0x67E] != 1 && ((filtered_joypad_H | filtered_joypad_L) & 0xc0) != 0)
        {
            Ram.g_ram[0x67E] = 1;
            Ram.g_ram[0x67C] >>= 1; // BYTE(spotlight_var1) >>= 1
        }
        if (Ram.g_ram[0x67E] != 0 && (Ram.g_ram[0x67C] += 8) >= 0xc0)
        {
            byte_7E02F0 ^= 1;
            music_control = 0xf3;
            sound_effect_ambient = 0;
            flag_unk1 = 0;
            some_animation_timer_steps = 0;
            button_mask_b_y = 0;
            link_state_bits = 0;
            link_cant_change_direction &= unchecked((byte)~1);
            subsubmodule_index = 0;
            submodule_index = 0;
            main_module_index = saved_module_for_menu;
            TMW_copy = 0; TSW_copy = 0;
            W12SEL_copy = 0; W34SEL_copy = 0; WOBJSEL_copy = 0;
            LoadGfx.IrisSpotlight_ResetTable();
        }
        else
        {
            if (sign8(--link_delay_timer_spin_attack))
            {
                int idx = some_animation_timer_steps + 1;
                if (idx != 4) some_animation_timer_steps = (byte)idx;
                link_delay_timer_spin_attack = kPrayingScene_Delays[idx];
            }
        }
    }

    private static Pair16U DesertHDMA_CalculateIrisShapeLine()
    {
        byte t = (byte)(LoadGfx.snes_divide((ushort)((byte)spotlight_var4 << 8), (byte)spotlight_var1) >> 1);
        byte r6 = (Ram.g_ram[0x67E] != 0) ? kPrayingScene_Tab1[t] : kPrayingScene_Tab0[t];
        ushort r8 = (ushort)(r6 * (byte)spotlight_var1 >> 8);
        if (Ram.g_ram[0x67E] != 0) r8 <<= 1;
        return new Pair16U(r6, r8);
    }

    // ========== Flute Menu ==========

    private static void Module0E_0A_FluteMenu()
    {
        switch (overworld_map_state)
        {
            case 0: WorldMap_FadeOut(); break;
            case 1: Set_birdtravel_var1(0, 0); WorldMap_LoadLightWorldMap(); break;
            case 2: WorldMap_LoadSpriteGFX(); break;
            case 3: WorldMap_Brighten(); break;
            case 4: some_menu_ctr = 0x10; overworld_map_state++; break;
            case 5: FluteMenu_HandleSelection(); break;
            case 6: WorldMap_RestoreGraphics(); break;
            case 7: FluteMenu_LoadSelectedScreen(); break;
            case 8: Overworld_LoadOverlayAndMap(); break;
            case 9: FluteMenu_FadeInAndQuack(); break;
        }
    }

    private static void FluteMenu_HandleSelection()
    {
        Point16U pt;
        if (some_menu_ctr == 0)
        {
            if (((joypad1L_last | joypad1H_last) & 0xc0) != 0)
            {
                if ((enhanced_features0 & Features.kFeatures0_CancelBirdTravel) != 0)
                    some_menu_ctr = joypad1L_last;
                if (ParallelWorlds.Of123 && joypad1H_last == 0x80)
                    some_menu_ctr = 0x40;   // (21:FBA0: B alone leaves the map, Link stays)
                overworld_map_state++;
                return;
            }
        }
        else
        {
            some_menu_ctr--;
        }
        if ((filtered_joypad_H & 10) != 0) { Set_birdtravel_var1(0, (byte)(Get_birdtravel_var1(0) - 1)); sound_effect_2 = 32; }
        if ((filtered_joypad_H & 5) != 0) { Set_birdtravel_var1(0, (byte)(Get_birdtravel_var1(0) + 1)); sound_effect_2 = 32; }
        Set_birdtravel_var1(0, (byte)(Get_birdtravel_var1(0) & 7));
        if (Partners.On || Partners.Elsewhere.Count != 0)
            WorldMap_HandlePlayers();
        else if ((ParallelWorlds.Of123 || (frame_counter & 0x10) != 0) && WorldMap_CalculateOamCoordinates(out pt))
        {
            if ((frame_counter & 0x10) != 0)
                WorldMap_AddSprite(16, 2, 0x3e, 0, (ushort)(pt.x - 4), (ushort)(pt.y - 4));
            else
                WorldMap_AddSprite(16, 0, 0x38, 0x7e, pt.x, pt.y);   // (21:FBE0: his place is marked between the blinks of his head)
        }
        ushort ybak = link_y_coord_spexit;
        ushort xbak = link_x_coord_spexit;
        for (int i = 7; i >= 0; i--)
        {
            // port: the game data's own places (FluteIcons), else the game's
            var (ix, iy) = FluteIcons != null ? (FluteIcons[i][0], FluteIcons[i][1]) : GameFluteIcon(i);
            bird_travel_x_lo[i] = (byte)ix;
            bird_travel_x_hi[i] = (byte)(ix >> 8);
            link_x_coord_spexit = (ushort)ix;
            bird_travel_y_lo[i] = (byte)iy;
            bird_travel_y_hi[i] = (byte)(iy >> 8);
            link_y_coord_spexit = (ushort)iy;
            if (WorldMap_CalculateOamCoordinates(out pt))
                WorldMap_AddSprite(i, 0, (i == Get_birdtravel_var1(0)) ? (byte)(0x30 + (frame_counter & 6)) : (byte)0x32, kBirdTravel_tab1[i], pt.x, pt.y);
        }
        link_x_coord_spexit = xbak;
        link_y_coord_spexit = ybak;
    }

    public static void FluteMenu_LoadSelectedScreen()
    {
        Overworld.FloodgateFills();
        if ((some_menu_ctr & 0x40) == 0)
            FluteMenu_LoadTransport();
        FluteMenu_LoadSelectedScreenPalettes();
        byte t = (byte)(Overworld.LookScreen & 0xbf);   // port: LookScreen (a mod's world)
        LoadGfx.DecompressAnimatedOverworldTiles((byte)((t == 3 || t == 5 || t == 7) ? 0x58 : 0x5a));
        Overworld_SetFixedColAndScroll();
        overworld_palette_aux_or_main = 0;
        hud_palette = 0;
        InitializeTilesets();
        overworld_map_state++;
        Ram.g_ram[0xB2] = 0; // BYTE(dung_draw_width_indicator)
        Overworld_LoadOverlays2();
        submodule_index--;
        sound_effect_2 = 16;
        if (Overworld.MusicByRules)
        {
            byte s = Overworld.FluteSongByRules();
            music_control = (byte)(Audio.ZeldaIsPlayingMusicTrack(s) ? 0xf3 : s);
            return;
        }
        byte m = Get_overworld_music((byte)overworld_screen_index);
        sound_effect_ambient = (byte)(m >> 4);
        music_control = (byte)(Audio.ZeldaIsPlayingMusicTrack((byte)(m & 0xf)) ? 0xf3 : m & 0xf);
    }

    public static void Overworld_LoadOverlayAndMap()
    {
        ushort bak1 = BitConverter.ToUInt16(Ram.g_ram, 0x10); // WORD(main_module_index)
        ushort bak2 = BitConverter.ToUInt16(Ram.g_ram, 0x200); // WORD(overworld_map_state)
        Overworld_LoadAndBuildScreen();
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x200), (ushort)(bak2 + 1));
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x10), bak1);
    }

    private static void FluteMenu_FadeInAndQuack()
    {
        if (++INIDISP_copy == 15)
            BirdTravel_Finish_Doit();
        else
            Sprite.Sprite_Main();
    }

    public static void BirdTravel_Finish_Doit()
    {
        overworld_map_state = 0;
        subsubmodule_index = 0;
        main_module_index = saved_module_for_menu;
        submodule_index = 0;
        HDMAEN_copy = mapbak_HDMAEN;
        AddBirdTravelSomething(0x27, 4);
        Sprite.Sprite_Main();
    }

    // ========== Overworld Map ==========

    private static void Messaging_OverworldMap()
    {
        switch (overworld_map_state)
        {
            case 0: WorldMap_FadeOut(); break;
            case 1: WorldMap_LoadLightWorldMap(); break;
            case 2: WorldMap_LoadDarkWorldMap(); break;
            case 3: WorldMap_LoadSpriteGFX(); break;
            case 4: WorldMap_Brighten(); break;
            case 5: WorldMap_PlayerControl(); break;
            case 6: WorldMap_RestoreGraphics(); break;
            case 7: WorldMap_ExitMap(); break;
        }
    }

    private static void WorldMap_FadeOut()
    {
        if (--INIDISP_copy != 0) return;
        mapbak_HDMAEN = HDMAEN_copy;
        EnableForceBlank();
        MOSAIC_copy = 3;
        overworld_map_state++;
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0xC211), BitConverter.ToUInt16(Ram.g_ram, 0x1C)); // WORD(mapbak_TM) = WORD(TM_copy)
        mapbak_BG1HOFS_copy2 = BG1HOFS_copy2;
        mapbak_BG2HOFS_copy2 = BG2HOFS_copy2;
        mapbak_BG1VOFS_copy2 = BG1VOFS_copy2;
        mapbak_BG2VOFS_copy2 = BG2VOFS_copy2;
        BG1HOFS_copy2 = BG2HOFS_copy2 = BG3HOFS_copy2 = 0;
        BG1VOFS_copy2 = BG2VOFS_copy2 = BG3VOFS_copy2 = 0;
        mapbak_CGWSEL = WORD(Ram.g_ram, 0x99);
        link_dma_graphics_index = 0x1fc;
        if ((byte)overworld_screen_index < 0x80)
        {
            link_y_coord_spexit = link_y_coord;
            link_x_coord_spexit = link_x_coord;
        }
        if (GameHost.InModWorld?.GameMapPoint() is var (gx, gy, _))
        {
            link_x_coord_spexit = (ushort)Math.Clamp(gx, 0, 4095);   // port: a mod's world standing for a place of the overworld:
            link_y_coord_spexit = (ushort)Math.Clamp(gy, 0, 4095);   // the map scrolled there (its head: WorldMap_HandleSprites)
        }
        if (GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2))
        {
            CGWSEL_copy = 0x80;
            CGADSUB_copy = 0x61;
        }
        sound_effect_2 = 16;
        if (!Overworld.MusicByRules)
            sound_effect_ambient = 5;
        music_control = 0xf2;
        BGMODE_copy = 7;
    }

    public static void WorldMap_LoadLightWorldMap()
    {
        WorldMap_FillTilemapWithEF();
        TM_copy = 0x11;
        TS_copy = 0;
        TransferMode7Characters();
        WorldMap_SetUpHDMA();
        LoadOverworldMapPalette();
        LoadActualGearPalettes();
        flag_update_cgram_in_nmi++;
        nmi_subroutine_index = 7;
        INIDISP_copy = 0;
        nmi_disable_core_updates++;
        overworld_map_state++;
    }

    public static void WorldMap_LoadDarkWorldMap()
    {
        if ((overworld_screen_index & 0x40) != 0 || GameHost.InModWorld?.GameMapPoint() is (_, _, true))   // port: its side
        {
            Array.Copy(Assets.GetDarkOverworldTilemap(), 0, Ram.g_ram, 0x1000, 1024); // memcpy(&uvram, kDarkOverworldTilemap, 1024)
            nmi_subroutine_index = 21;
        }
        overworld_map_state++;
    }

    private static void WorldMap_LoadSpriteGFX()
    {
        load_chr_halfslot_even_odd = 0x10;
        Graphics_LoadChrHalfSlot();
        load_chr_halfslot_even_odd = 0;
        overworld_map_state++;
    }

    private static void WorldMap_Brighten()
    {
        if (++INIDISP_copy == 15) overworld_map_state++;
    }

    // port: with the items on L, R and X turned off, the one left on X is not used: X is the map's again (the C: Select's)
    public static bool ItemHoldsX => Features.hud_cur_item_x != 0
        && (!GameHost.PortAdditions || (Features.enhanced_features0 & Features.kFeatures0_SwitchLR) != 0);

    public static bool DidPressButtonForMap()
    {
        if (ItemHoldsX)
            return (filtered_joypad_H & 0x20) != 0 || FourthItem.MapPressed;   // port: X, where that item has a button of its own
        else
            return (filtered_joypad_L & 0x40) != 0;
    }

    // port: B leaves the maps too, the world's from near as from far (a player whose map button does not answer was kept in it)
    /// <summary>Port: one of the game's maps is open, and B leaves it now.</summary>
    public static bool MapIsOpen => main_module_index == 0x0e && (submodule_index == 7 && overworld_map_state == 5 || submodule_index == 3 && overworld_map_state == 3);
    /// <summary>Port: out of the map open, as with B.</summary>
    public static void LeaveMap()
    {
        if (!MapIsOpen) return;
        overworld_map_state += (byte)(submodule_index == 7 ? 1 : 2);
        if (submodule_index == 3) dungmap_init_state = 0;
    }

    /// <summary>Port: several players: A on a map asks for the one with everybody, in every world (the player who did; -1: nobody).</summary>
    public static int PlayersMapAsked = -1;
    private static void AsksForPlayers()
    {
        if ((Partners.On || Partners.Elsewhere.Count != 0) && (filtered_joypad_L & 0x80) != 0)
            PlayersMapAsked = Partners.Here;
    }

    private static bool LeavesMapWithB => GameHost.PortAdditions && (filtered_joypad_H & 0x80) != 0;

    private static void WorldMap_PlayerControl()
    {
        if ((overworld_map_flags & 0x80) != 0)
        {
            overworld_map_flags &= unchecked((byte)~0x80);
            OverworldMap_SetupHdma();
        }
        AsksForPlayers();
        if (overworld_map_flags == 0 && DidPressButtonForMap() || LeavesMapWithB)
        {
            overworld_map_state++;
            return;
        }
        if (Ram.g_ram[0xB2] != 0) // BYTE(dung_draw_width_indicator)
        {
            Ram.g_ram[0xB2]--;
        }
        else if ((filtered_joypad_L & 0x30) != 0 || DidPressButtonForMap())
        {
            sound_effect_2 = 36;
            Ram.g_ram[0xB2] = 8;
            int t = overworld_map_flags ^ 1;
            overworld_map_flags = (byte)(t | 0x80);
            timer_for_mode7_zoom = kOverworldMap_Timer[t];
            if (timer_for_mode7_zoom == 12)
            {
                BG1VOFS_copy2 = (ushort)((link_y_coord_spexit >> 4) - 0x48 & (0xff00 | VersionTables.Byte("kWorldMap_PlayerControl_MaskY", 0xfe)));
                M7Y_copy = (ushort)(BG1VOFS_copy2 + 0x100);
                ushort t0 = (ushort)((link_x_coord_spexit >> 4) - 0x80);
                ushort t1 = (ushort)((5 * (sign16(t0) ? (ushort)(-(short)t0) : t0)) >> 1);
                ushort t2 = sign16(t0) ? (ushort)(-(short)t1) : t1;
                BG1HOFS_copy2 = (ushort)(t2 + 0x80 & (0xff00 | VersionTables.Byte("kWorldMap_PlayerControl_MaskX", 0xfe)));
            }
            else
            {
                BG1VOFS_copy2 = 200;
                M7Y_copy = 200 + 256;
                BG1HOFS_copy2 = 128;
            }
        }
        if (overworld_map_flags != 0)
        {
            int k = (joypad1H_last & 12) >> 1;
            if (BG1VOFS_copy2 != (ushort)kOverworldMap_Table2[k])
            {
                BG1VOFS_copy2 = (ushort)(BG1VOFS_copy2 + kOverworldMap_Table3[k]);
                M7Y_copy = (ushort)(BG1VOFS_copy2 + 0x100);
            }
            k = (joypad1H_last & 3) * 2 + 1;
            if (BG1HOFS_copy2 != (ushort)kOverworldMap_Table2[k])
                BG1HOFS_copy2 = (ushort)(BG1HOFS_copy2 + kOverworldMap_Table3[k]);
        }
        WorldMap_HandleSprites();
    }

    private static void WorldMap_RestoreGraphics()
    {
        if (--INIDISP_copy != 0) return;
        EnableForceBlank();
        overworld_map_state++;
        Array.Copy(Ram.g_ram, Ram.aux_palette_buffer_offset, Ram.g_ram, Ram.main_palette_buffer_offset, 512);
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x99), mapbak_CGWSEL);
        BG3HOFS_copy2 = BG3VOFS_copy2 = 0;
        BG1HOFS_copy2 = mapbak_BG1HOFS_copy2;
        BG2HOFS_copy2 = mapbak_BG2HOFS_copy2;
        BG1VOFS_copy2 = mapbak_BG1VOFS_copy2;
        BG2VOFS_copy2 = mapbak_BG2VOFS_copy2;
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x1C), BitConverter.ToUInt16(Ram.g_ram, 0xC211)); // WORD(TM_copy) = WORD(mapbak_TM)
        Attract_SetUpConclusionHDMA();
    }

    public static void Attract_SetUpConclusionHDMA()
    {
        HdmaSetup(0xABDDD, 0xABDDD, 0x42, kM7A_lo, kM7D_lo, 0);
        HDMAEN_copy = 0x80;
        BGMODE_copy = 9;
        nmi_disable_core_updates = 0;
    }

    private static void WorldMap_ExitMap()
    {
        overworld_palette_aux_or_main = 0;
        hud_palette = 0;
        InitializeTilesets();
        flag_update_cgram_in_nmi++;
        Ram.g_ram[0xB2] = 0;
        overworld_map_state = 0;
        subsubmodule_index = 0;
        main_module_index = saved_module_for_menu;
        submodule_index = 32;
        vram_upload_offset = 0;
        HDMAEN_copy = mapbak_HDMAEN;
        if (!Overworld.MusicByRules)
            sound_effect_ambient = (byte)(Get_overworld_music((byte)overworld_screen_index) >> 4);
        sound_effect_2 = 0x10;
        music_control = 0xf3;
    }

    private static void WorldMap_SetUpHDMA()
    {
        BG1HOFS_copy2 = 0x80;
        BG1VOFS_copy2 = 0xc8;
        M7Y_copy = 0x1c9;
        M7X_copy = 0x100;
        W12SEL_copy = 0; W34SEL_copy = 0; WOBJSEL_copy = 0; TMW_copy = 0; TSW_copy = 0;
        if (main_module_index == 20)
        {
            HdmaSetup(0xABDDD, 0xABDDD, 0x42, kM7A_lo, kM7D_lo, 0);
            HDMAEN_copy = 0xc0;
        }
        else if (submodule_index != 10 && !WorldMap_OpensWhole)
        {
            byte_7E0635 = 4;
            timer_for_mode7_zoom = 12;
            overworld_map_flags = 1;
            BG1VOFS_copy2 = (ushort)((link_y_coord_spexit >> 4) - 0x48 & (0xff00 | VersionTables.Byte("kWorldMap_SetUpHDMA_MaskY", 0xfe)));
            M7Y_copy = (ushort)(BG1VOFS_copy2 + 0x100);
            ushort t0 = (ushort)((link_x_coord_spexit >> 4) - 0x80);
            ushort t1 = (ushort)((5 * (sign16(t0) ? (ushort)(-(short)t0) : t0)) >> 1);
            ushort t2 = sign16(t0) ? (ushort)(-(short)t1) : t1;
            BG1HOFS_copy2 = (ushort)(t2 + 0x80 & (0xff00 | VersionTables.Byte("kWorldMap_SetUpHDMA_MaskX", 0xfe)));
            OverworldMap_SetupHdma();
            HDMAEN_copy = 0xc0;
        }
        else
        {
            byte_7E0635 = 4;
            timer_for_mode7_zoom = 33;
            overworld_map_flags = 0;
            HdmaSetup(0xABDCF, 0xABDCF, 0x42, kM7A_lo, kM7D_lo, 10);
            HDMAEN_copy = 0xc0;
        }
    }

    // port: the Real world and Parchment maps open on the whole world (the host's camera pulls back to it from where Link
    // is). The special areas (Zora's Domain...) are not on the map, so nothing pulls back: whole from the start, not
    // close on the edge of the world, half of it sea.
    private static bool WorldMap_OpensWhole =>
        GameHost.PortAdditions && (Config.WholeMapGiven ?? Config.Instance.WorldMap >= 2) && (byte)overworld_screen_index >= 0x80;

    private static void OverworldMap_SetupHdma()
    {
        ReadOnlySpan<uint> kOverworldMap_TableLow = [0xabdcf, 0xabdd6];
        uint a = kOverworldMap_TableLow[overworld_map_flags & 1];
        HdmaSetup(a, a, 0x42, kM7A_lo, kM7D_lo, 10);
    }

    private static void WorldMap_FillTilemapWithEF()
    {
        ushort[] dst = Env.vram;
        for (int i = 0; i != 0x4000; i++)
            dst[i] = (ushort)((dst[i] & 0xff00) | 0xef);  // BYTE(dst[i]) = 0xef
    }

    // ========== World Map Sprites ==========

    // Port: several players: the head of each, in their color, blinking as his.
    private static void WorldMap_HandlePlayers()
    {
        if ((frame_counter & 0x10) == 0)
            return;
        Span<(float X, float Y)> at = stackalloc (float, float)[Partners.Count];
        for (int i = 0; i < at.Length; i++)
        {
            var (x, y) = GameHost.InModWorld?.GameMapPoint() is var (gx, gy, _) ? (gx, gy)
                : (byte)overworld_screen_index >= 0x80 ? (link_x_coord_spexit, link_y_coord_spexit) : (Partners.X(i), Partners.Y(i));
            at[i] = WorldMap_PointOf(x, y, out int mx, out int my) ? Partners.MarkAt(i, mx, my) : (short.MinValue, 0);
        }
        int off = at.IndexOf((short.MinValue, 0));   // (they are all on the same screen of the world, or nearly)
        if (off >= 0)
            at = at[..off];
        Partners.MoveApart(at, 13);
        for (int i = at.Length - 1; i >= 0; i--)
            GameHost.Player.DrawPartnerMark(i, (int)MathF.Round(at[i].X) - 8, (int)MathF.Round(at[i].Y) - 8, small: false);
        // those who are elsewhere in this world
        foreach (var far in Partners.Elsewhere)
            if (far.Dark == ((savegame_is_darkworld & 0x40) != 0) && WorldMap_PointOf(far.MapX, far.MapY, out int fx, out int fy))
                GameHost.Player.DrawPartnerMark(Partners.Most + far.Player, fx - 8, fy - 8, small: false);
    }

    private static void WorldMap_HandleSprites()
    {
        Point16U pt;
        if (Partners.On || Partners.Elsewhere.Count != 0)
            WorldMap_HandlePlayers();
        else if (GameHost.InModWorld?.GameMapPoint() is var (gx, gy, _))
        {
            // port: a mod's world standing for a place of the overworld, maybe past its edges (the map's border woods):
            // Link's head placed by signed math
            if ((frame_counter & 0x10) != 0 && WorldMap_PointOf(gx, gy, out int mx, out int my) && mx > -16 && mx < 0x110)
                WorldMap_AddSprite(0, 2, 0x3e, 0, (ushort)(mx - 4), (ushort)(my - 4));
        }
        else if ((frame_counter & 0x10) != 0 && WorldMap_CalculateOamCoordinates(out pt))
            WorldMap_AddSprite(0, 2, 0x3e, 0, (ushort)(pt.x - 4), (ushort)(pt.y - 4));
        ushort ybak = link_y_coord_spexit;
        ushort xbak = link_x_coord_spexit;
        int k = 15;
        // the C: overworld_screen_index < 0x40 - a screen of the light world, not a special area (0x80 and on)
        if ((byte)overworld_screen_index < 0x80 && GameHost.InHomeWorld((byte)overworld_screen_index) && (bird_travel_x_lo[k] | bird_travel_x_hi[k] | bird_travel_y_lo[k] | bird_travel_y_hi[k]) != 0)
        {
            if (frame_counter == 0) Set_birdtravel_var1(k, (byte)(Get_birdtravel_var1(k) + 1));
            link_x_coord_spexit = (ushort)(bird_travel_x_hi[k] << 8 | bird_travel_x_lo[k]);
            link_y_coord_spexit = (ushort)(bird_travel_y_hi[k] << 8 | bird_travel_y_lo[k]);
            if (WorldMap_CalculateOamCoordinates(out pt))
                WorldMap_AddSprite(15, 2, kOverworldMap_Table4[frame_counter >> 1 & 3], 0x6a, pt.x, pt.y);
        }
        if (WorldMap_HostMarks()) goto out_label;   // port: a mod's (Game.World.Map.MarksNow)
        if ((Get_save_ow_event_info(0x5b) & 0x20) != 0 || ((((savegame_map_icons_indicator >= 6) ? 1 : 0) ^ is_in_dark_world) & 1) != 0)
            goto out_label;
        k = savegame_map_icons_indicator;
        WorldMap_HandleCrystalSprite(k, s_marks?[0][0] ?? kOwMapCrystal0_x, s_marks?[0][1] ?? kOwMapCrystal0_y, s_marks?[0][2] ?? kOwMapCrystal0_tab, 14, 0);
        WorldMap_HandleCrystalSprite(k, s_marks?[1][0] ?? kOwMapCrystal1_x, s_marks?[1][1] ?? kOwMapCrystal1_y, s_marks?[1][2] ?? kOwMapCrystal1_tab, 13, 1);
        WorldMap_HandleCrystalSprite(k, s_marks?[2][0] ?? kOwMapCrystal2_x, s_marks?[2][1] ?? kOwMapCrystal2_y, s_marks?[2][2] ?? kOwMapCrystal2_tab, 12, 2);
        WorldMap_HandleCrystalSprite_NoPendant(k, s_marks?[3][0] ?? kOwMapCrystal3_x, s_marks?[3][1] ?? kOwMapCrystal3_y, s_marks?[3][2] ?? kOwMapCrystal3_tab, 11, 3);
        WorldMap_HandleCrystalSprite_NoPendant(k, s_marks?[4][0] ?? kOwMapCrystal4_x, s_marks?[4][1] ?? kOwMapCrystal4_y, s_marks?[4][2] ?? kOwMapCrystal4_tab, 10, 4);
        WorldMap_HandleCrystalSprite_NoPendant(k, s_marks?[5][0] ?? kOwMapCrystal5_x, s_marks?[5][1] ?? kOwMapCrystal5_y, s_marks?[5][2] ?? kOwMapCrystal5_tab, 9, 5);
        WorldMap_HandleCrystalSprite_NoPendant(k, s_marks?[6][0] ?? kOwMapCrystal6_x, s_marks?[6][1] ?? kOwMapCrystal6_y, s_marks?[6][2] ?? kOwMapCrystal6_tab, 8, 6);
    out_label:
        link_x_coord_spexit = xbak;
        link_y_coord_spexit = ybak;
    }

    private static void WorldMap_HandleCrystalSprite(int k, ushort[] cx, ushort[] cy, ushort[] ctab, int sprIdx, int crystalIdx)
    {
        if (OverworldMap_CheckForPendant(crystalIdx) || OverworldMap_CheckForCrystal(crystalIdx) || sign16(cx[k])) return;
        WorldMap_HandleCrystalSpriteCore(k, cx, cy, ctab, sprIdx);
    }

    private static void WorldMap_HandleCrystalSprite_NoPendant(int k, ushort[] cx, ushort[] cy, ushort[] ctab, int sprIdx, int crystalIdx)
    {
        if (OverworldMap_CheckForCrystal(crystalIdx) || sign16(cx[k])) return;
        WorldMap_HandleCrystalSpriteCore(k, cx, cy, ctab, sprIdx);
    }

    private static void WorldMap_HandleCrystalSpriteCore(int k, ushort[] cx, ushort[] cy, ushort[] ctab, int sprIdx)
    {
        link_x_coord_spexit = cx[k];
        link_y_coord_spexit = cy[k];
        byte t = (byte)(ctab[k] >> 8);
        if (t != 0)
        {
            if (t != 100 && (frame_counter & 0x10) != 0) return;
            link_x_coord_spexit -= 4; link_y_coord_spexit -= 4;
        }
        Point16U pt;
        if (WorldMap_CalculateOamCoordinates(out pt))
        {
            ushort info = ctab[k];
            byte ext = 2;
            if ((info >> 8) == 0) { info = (ushort)(kOwMap_tab2[frame_counter >> 3 & 3] << 8 | 0x32); ext = 0; }
            WorldMap_AddSprite(sprIdx, ext, (byte)info, (byte)(info >> 8), pt.x, pt.y);
        }
    }

    /// <summary>port: the world points the game (and the mods, WorldMap_PointOf) placed on its map this frame, and where
    /// its table put each on the picture (the HD maps, exact, put each where it really is).</summary>
    public static readonly System.Collections.Generic.List<(int X, int Y, int SX, int SY)> MapPoints = new();
    private static int s_mapPointsFrame = -1;

    private static void NoteMapPoint(int x, int y, int sx, int sy)
    {
        if (s_mapPointsFrame != frame_counter)
        {
            MapPoints.Clear();
            s_mapPointsFrame = frame_counter;
        }
        MapPoints.Add((x, y, sx, sy));
    }

    private static bool WorldMap_CalculateOamCoordinates(out Point16U pt)
    {
        bool shown = WorldMap_CalculateOamCoordinates_(out pt);
        if (shown)
            NoteMapPoint(link_x_coord_spexit, link_y_coord_spexit, (short)pt.x, (short)pt.y);
        return shown;
    }

    private static bool WorldMap_CalculateOamCoordinates_(out Point16U pt)
    {
        pt = new Point16U();
        if (overworld_map_flags == 0)
        {
            int j = -(link_y_coord_spexit >> 4) + M7Y_copy + (link_y_coord_spexit >> 3 & 1) - 0xc0;
            byte t0 = kOverworldMap_tab1[j];
            byte yval = (byte)(13 * t0 >> 4);
            byte at = (byte)(link_x_coord_spexit >> 4);
            bool below = at < 0x80;
            at -= 0x80;
            if (sign8(at)) at = (byte)~at;
            byte t1 = (byte)(((yval < 224 ? yval : 0) * 0x54 >> 8) + 0xb2);
            byte t2 = (byte)(at * t1 >> 8);
            byte t3 = (byte)(below ? 0x80 - t2 : t2 + 0x80);
            pt.x = (ushort)(t3 - BG1HOFS_copy2 + 0x80);
            pt.y = (ushort)(yval + 12);
            return true;
        }
        else
        {
            ushort t0 = (ushort)(-(link_y_coord_spexit >> 4) + M7Y_copy - 0x80);
            if (t0 >= 0x100) return false;
            ushort t1 = (ushort)(t0 * 37 >> 4);
            if (t1 >= 333) return false;
            byte yval = kOverworldMap_tab1[t1];
            ushort t2 = link_x_coord_spexit;
            bool belowFlag = t2 < 0x7F8;
            t2 -= 0x7f8;
            if (sign16(t2)) t2 = (ushort)(-(short)t2);
            byte t3 = (byte)(yval < 226 ? yval : 0);
            byte t4 = (byte)((t3 * 84 >> 8) + 178);
            byte t5 = (byte)((byte)t2 * t4 >> 8);
            ushort t6 = (ushort)((byte)(t2 >> 8) * t4 + t5);
            ushort t7 = belowFlag ? (ushort)(0x800 - t6) : (ushort)(t6 + 0x800);
            bool below2 = t7 < 0x800;
            t7 -= 0x800;
            ushort t8 = below2 ? (ushort)(-(short)t7) : t7;
            byte t9 = (byte)((byte)t8 * 45 >> 8);
            ushort t10 = (ushort)((t8 >> 8) * 45 + t9);
            ushort t11 = below2 ? (ushort)(0x80 - t10) : (ushort)(t10 + 0x80);
            ushort xval = (ushort)(t11 - BG1HOFS_copy2);
            int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x48 : 0;
            if ((ushort)(xval + 0x80 + xt) >= (0x100 + xt * 2)) return false;
            pt.x = (ushort)(xval + 0x81);
            pt.y = (ushort)(yval + 16);
            return true;
        }
    }

    /// <summary>Port (modding, Game.Map.ScreenPoint): where a world point shows on the map now, as
    /// WorldMap_CalculateOamCoordinates places the crystals' marks, but also past the 256 pixels of the game's view
    /// (the wide view's sides; x may be negative or past 256). Reads only.</summary>
    public static bool WorldMap_PointOf(int x, int y, out int sx, out int sy)
    {
        bool shown = PointOf(x, y, out sx, out sy);
        if (shown)
            NoteMapPoint(x, y, sx, sy);
        return shown;
    }

    private static bool PointOf(int x, int y, out int sx, out int sy)
    {
        sx = sy = 0;
        if (overworld_map_flags == 0)
        {
            int j = -(y >> 4) + M7Y_copy + (y >> 3 & 1) - 0xc0;
            if (j < 0 || j >= kOverworldMap_tab1.Length) return false;
            byte yval = (byte)(13 * kOverworldMap_tab1[j] >> 4);
            int at = (x >> 4) - 0x80;
            int t1 = ((yval < 224 ? yval : 0) * 0x54 >> 8) + 0xb2;
            int off = Math.Abs(at) * t1 >> 8;
            sx = 0x80 + (at < 0 ? -off : off) - (short)BG1HOFS_copy2 + 0x80;   // (the scroll may be negative: the map's left side)
            sy = yval + 12;
            return true;
        }
        int t0 = -(y >> 4) + M7Y_copy - 0x80;
        if (t0 < 0 || t0 >= 0x100) return false;
        int tt = t0 * 37 >> 4;
        if (tt >= 333 || tt >= kOverworldMap_tab1.Length) return false;
        byte yv = kOverworldMap_tab1[tt];
        int dx = x - 0x7f8;
        int t4 = ((yv < 226 ? yv : 0) * 84 >> 8) + 178;
        int t6 = Math.Abs(dx) * t4 >> 8;
        int t8 = Math.Abs(dx < 0 ? -t6 : t6);
        int t10 = t8 * 45 >> 8;
        sx = 0x80 + (dx < 0 ? -t10 : t10) - (short)BG1HOFS_copy2 + 0x81;
        sy = yv + 16;
        return true;
    }

    private static void WorldMap_AddSprite(int spr, int big, int flags, int ch, ushort x, ushort y)  // 8ac51c
    {
        if ((frame_counter & 0x10) == 0 && ch == 100)
        {
            System.Diagnostics.Debug.Assert(spr >= 8);
            ch = s_hostNumber is >= 1 and <= 7 ? kCrystalNumbers[s_hostNumber - 1] : kOverworldMapData[spr - 8];   // port: a mod's mark says its number
            flags = 0x32;
            big = 0;
        }
        else
        {
            x -= 4;
            y -= 4;
        }
        if ((enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0)
            big |= (x >> 8 & 1);
        if (MirrorWorld.Map)
            flags ^= 0x40;   // port: its number is read as ever on the mirrored map
        Oam.SetOamPlain(Oam.oam_buf + spr * 4, (byte)x, (byte)y, (byte)ch, (byte)flags, (byte)big);
    }

    private static bool OverworldMap_CheckForPendant(int k)
    {
        return (savegame_map_icons_indicator == 3) && (link_which_pendants & kPendantBitMask[k]) != 0;
    }

    private static bool OverworldMap_CheckForCrystal(int k)
    {
        return (savegame_map_icons_indicator == 7) && (link_has_crystals & kCrystalBitMask[k]) != 0;
    }

    // ========== Dungeon Map ==========

    private static readonly Action[] kDungMapSubmodules = {
        DungMap_Backup, Module0E_03_01_DrawMap, DungMap_LightenUpMap,
        DungeonMap_HandleInputAndSprites, DungMap_4, DungMap_FadeMapToBlack,
        DungeonMap_RecoverGFX, ToggleStarTilesAndAdvance, DungMap_RestoreOld,
    };

    private static void Module0E_03_DungeonMap() { kDungMapSubmodules[overworld_map_state](); }

    private static readonly Action[] kDungMapInit = {
        Module0E_03_01_00_PrepMapGraphics, Module0E_03_01_01_DrawLEVEL,
        Module0E_03_01_02_DrawFloorsBackdrop, Module0E_03_01_03_DrawRooms,
        DungeonMap_DrawRoomMarkers,
    };

    private static void Module0E_03_01_DrawMap() { kDungMapInit[dungmap_init_state](); }

    private static void Module0E_03_01_00_PrepMapGraphics()
    {
        byte hdmaen_bak = HDMAEN_copy;
        HDMAEN_copy = 0;
        mapbak_main_tile_theme_index = main_tile_theme_index;
        mapbak_sprite_graphics_index = sprite_graphics_index;
        mapbak_aux_tile_theme_index = aux_tile_theme_index;
        mapbak_TM = TM_copy;
        mapbak_TS = TS_copy;
        main_tile_theme_index = 32;
        sprite_graphics_index = (byte)(0x80 | (byte)cur_palace_index_x2 >> 1);
        aux_tile_theme_index = 64;
        TM_copy = 0x16;
        TS_copy = 1;
        EraseTileMaps_dungeonmap();
        InitializeTilesets();
        overworld_palette_aux_or_main = 0x200;
        Palette_Load_DungeonMapBG();
        Palette_Load_DungeonMapSprite();
        hud_palette = 1;
        Palette_Load_HUD();
        LoadActualGearPalettes();
        flag_update_cgram_in_nmi++;
        dungmap_init_state++;
        HDMAEN_copy = hdmaen_bak;
        nmi_load_bg_from_vram = 9;
        nmi_disable_core_updates = 9;
    }

    private static void Module0E_03_01_01_DrawLEVEL()
    {
        int idx = kDungMap_Tab0[cur_palace_index_x2 >> 1] >> 1;
        if (idx >= 0)
        {
            int dstBase = vram_upload_data_offset;
            if (GameCode.Has(CodeDifference.PalLevelLabel))
            {
                DungeonMap_DrawLevelLabelPal(dstBase, idx);
                dungmap_init_state++;
                return;
            }
            Ram.g_ram[dstBase + 32] = 0xff;
            BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(dstBase + 14), kDungMap_Tab1[idx]);
            BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(dstBase + 14 + 16), kDungMap_Tab2[idx]);
            for (int j = 13; j >= 0; j--)
            {
                Ram.g_ram[dstBase + j] = kDungMap_Tab3[j];
                Ram.g_ram[dstBase + j + 16] = kDungMap_Tab4[j];
            }
            nmi_load_bg_from_vram = 1;
        }
        dungmap_init_state++;
    }

    private static void Module0E_03_01_02_DrawFloorsBackdrop()
    {
        int offs = 0;
        ushort t5 = kDungMap_Tab5[cur_palace_index_x2 >> 1];
        if ((t5 & 0x100) != 0)
        {
            for (int i = 0; i < 21; i++)
                Set_vram_upload_data(offs++, kDungMap_Tab6[i]);
            ushort t = 0x1123;
            for (int i = 0; i < 16; i++, t += 0x20, offs += 3)
            {
                Set_vram_upload_data(offs + 0, swap16(t));
                Set_vram_upload_data(offs + 1, 0xE40);
                Set_vram_upload_data(offs + 2, 0x1B2E);
            }
        }
        int t7 = kDungMap_Tab7[(byte)t5 >= 0x50 ? (((byte)t5 >> 4) - 4) : (t5 & 0xf) >= 5 ? (t5 & 0xf) : 0];
        int t7_org = t7;
        int j2 = 0;
        do
        {
            Set_vram_upload_data(offs++, swap16((ushort)t7));
            Set_vram_upload_data(offs++, 0xe40);
            Set_vram_upload_data(offs++, (ushort)(kDungMap_Tab8[j2] + ((t5 & 0x200) != 0 ? 0x400 : 0)));
            j2 += (j2 != 6) ? 1 : 0;
        } while ((t7 += 0x20) < 0x1360);
        vram_upload_offset = (ushort)(offs * 2);
        DungeonMap_BuildFloorListBoxes((byte)t5, (ushort)t7_org);
        Ram.g_ram[vram_upload_data_offset + vram_upload_offset] = 0xff;
        dungmap_init_state++;
        nmi_load_bg_from_vram = 1;
    }

    private static void DungeonMap_BuildFloorListBoxes(byte t5, ushort r14)
    {
        int n = (t5 & 0xf) + (t5 >> 4);
        r14 = (ushort)(r14 - 0x40 + 2);
        r14 += (ushort)((t5 & 0xf) * 0x40);
        int offs = vram_upload_offset >> 1;
        int i = 0;
        do
        {
            int x = 0;
        loop2:
            Set_vram_upload_data(offs++, swap16(r14));
            Set_vram_upload_data(offs++, 0x700);
            do
            {
                Set_vram_upload_data(offs++, kDungMap_Tab9[x++]);
                if (x == 4) { r14 += 0x20; goto loop2; }
            } while (x != 8);
            r14 = (ushort)(r14 - 0x40 - 0x20);
        } while (++i < n);
        vram_upload_offset = (ushort)(offs * 2);
    }

    private static void Module0E_03_01_03_DrawRooms()
    {
        dungmap_var2 = 0;
        dungmap_idx = 0;
        byte t = (byte)(-(kDungMap_Tab5[cur_palace_index_x2 >> 1] & 0xf));
        if (BitConverter.ToUInt16(Ram.g_ram, 0xA4) != t) // WORD(dung_cur_floor)
        {
            dungmap_cur_floor = dung_cur_floor;
        }
        else
        {
            dungmap_cur_floor = (ushort)(BitConverter.ToUInt16(Ram.g_ram, 0xA4) + 1);
            dungmap_idx += 2;
        }
        DungeonMap_DrawFloorNumbersByRoom(0, unchecked((ushort)~0x1000));
        DungeonMap_DrawBorderForRooms(0, unchecked((ushort)~0x1000));
        DungeonMap_DrawDungeonLayout(0);
        Ram.g_ram[0x20E]--; // BYTE(dungmap_cur_floor)--
        DungeonMap_DrawFloorNumbersByRoom(0x300, unchecked((ushort)~0x1000));
        DungeonMap_DrawBorderForRooms(0x300, unchecked((ushort)~0x1000));
        DungeonMap_DrawDungeonLayout(0x300);
        dungmap_cur_floor++;
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(6), (ushort)0);
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(10), (ushort)0);
        nmi_subroutine_index = 8;
        Ram.g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)
        dungmap_init_state++;
    }

    private static void DungeonMap_DrawBorderForRooms(ushort pd, ushort mask)
    {
        for (int i = 0; i != 4; i++)
            Set_messaging_buf(((kDungMap_Tab10[i] + pd) & 0xfff) >> 1, (ushort)(kDungMap_Tab11[i] & mask));
        for (int i = 0; i != 2; i++)
        {
            int r4 = kDungMap_Tab12[i] + pd;
            for (int j = 0; j != 20; j += 2)
                Set_messaging_buf(((r4 + j) & 0xfff) >> 1, (ushort)(kDungMap_Tab13[i] & mask));
        }
        for (int i = 0; i != 2; i++)
        {
            int r4 = kDungMap_Tab14[i] + pd;
            for (int j = 0; j != 0x280; j += 0x40)
                Set_messaging_buf(((r4 + j) & 0xfff) >> 1, (ushort)(kDungMap_Tab15[i] & mask));
        }
    }

    private static void DungeonMap_DrawFloorNumbersByRoom(ushort pd, ushort r8)
    {
        ushort p = 0xDE;
        do
        {
            int t = ((p + pd) & 0xfff) >> 1;
            Set_messaging_buf(t, 0xf00);
            Set_messaging_buf(t + 1, 0xf00);
        } while ((p += 0x40) != 0x39e);
        int tt = ((0x35e + pd) & 0xfff) >> 1;
        ushort q1 = (ushort)(((dungmap_cur_floor & 0x80) != 0) ? 0x1F1C : kDungMap_Tab16[dungmap_cur_floor & 0xf]);
        ushort q2 = (ushort)(((dungmap_cur_floor & 0x80) != 0) ? kDungMap_Tab16[(byte)~(byte)dungmap_cur_floor] : 0x1F1D);
        if (GameCode.Has(CodeDifference.PalFloorNames))
            (q1, q2) = DungeonMap_FloorNamePal(q1, q2);
        Set_messaging_buf(tt + 0, (ushort)(q1 & r8));
        Set_messaging_buf(tt + 1, (ushort)(q2 & r8));
    }

    private static void DungeonMap_DrawDungeonLayout(int pd)
    {
        for (int i = 0; i < 5; i++)
            DungeonMap_DrawSingleRowOfRooms(i, ((292 + 128 * i + pd) & 0xfff) >> 1);
    }

    private static void DungeonMap_DrawSingleRowOfRooms(int i, int arg_x)
    {  // 8ae5bc
        ushort t5 = kDungMap_Tab5[cur_palace_index_x2 >> 1];
        int dungmask = Ram.kUpperBitmasks[cur_palace_index_x2 >> 1];

        for (int j = 0; j < 5; j++, arg_x += 2)
        {
            int r14 = (byte)(dungmap_cur_floor + (t5 & 0xf));
            MemBlk curp = GetDungmapFloorLayout();
            byte v = curp.ptr[curp.offset + r14 * 25 + i * 5 + j];
            ushort yv;
            if (v == 0xf)
            {
                yv = 0x51;
            }
            else
            {
                r14 = Get_save_dung_info(v) & 0xf;
                int k = 0, count = 0;
                for (; curp.ptr[curp.offset + k] != v; k++)
                    count += (curp.ptr[curp.offset + k] != 0xf) ? 1 : 0;
                yv = GetOtherDungmapInfo(count);
            }

            // The four quadrants (C: blocks write_3..write_6), identical logic with bits 8,4,2,1.
            Set_messaging_buf(arg_x, DungeonMap_RoomQuadrant(kDungMap_Tab23[yv * 4 + 0], r14, 8, dungmask));
            Set_messaging_buf(arg_x + 1, DungeonMap_RoomQuadrant(kDungMap_Tab23[yv * 4 + 1], r14, 4, dungmask));
            Set_messaging_buf(arg_x + 32, DungeonMap_RoomQuadrant(kDungMap_Tab23[yv * 4 + 2], r14, 2, dungmask));
            Set_messaging_buf(arg_x + 33, DungeonMap_RoomQuadrant(kDungMap_Tab23[yv * 4 + 3], r14, 1, dungmask));
        }
    }

    private static ushort DungeonMap_RoomQuadrant(ushort r12, int r14, int bit, int dungmask)
    {
        ushort r12_org = r12;
        if (r12 != 0xB00 && (r14 & bit) == 0)
        {
            if ((r12 & 0x1000) == 0)
                r12 = 0x400;
            else if ((link_dungeon_map & dungmask) != 0)
                return (ushort)((r12 & ~0x1c00) | 0xc00);  // goto write_N
            else
                r12 = 0;
        }
        else
        {
            r12 = 0;
        }
        return ((link_dungeon_map & dungmask) != 0 || (r14 & bit) != 0) ? (ushort)(r12 + r12_org) : (ushort)0xb00;
    }

    private static void DungeonMap_DrawRoomMarkers()
    {  // 8ae823
        int dung = cur_palace_index_x2 >> 1;
        byte t5 = (byte)(kDungMap_Tab5[dung] & 0xf);
        byte floor1 = (byte)(t5 + dung_cur_floor);

        ushort room = (ushort)RoomStore.Here;
        for (int ii = 0; ii != 3; ii++)
        {
            if (room == kDungMap_Tab21[ii])
                room = kDungMap_Tab22[ii];
        }
        MemBlk roomp = GetDungmapFloorLayout();
        int curp = roomp.offset + floor1 * 25;
        int i;

        byte xcoord = 0, ycoord = 0;
        for (i = 0; i < 25 && roomp.ptr[curp++] != (byte)room; i++)
        {
            if (xcoord < 64)
                xcoord += 16;
            else
            {
                xcoord = 0; ycoord += 16;
            }
        }
        dungmap_var3 = (ushort)(xcoord + 0x90);
        dungmap_var3 += (ushort)((link_x_coord & 0x1e0) >> 5);

        dungmap_var6 = ycoord;

        dungmap_var5 = (ushort)(ycoord + kDungMap_Tab24[dungmap_idx >> 1]);
        dungmap_var5 += (ushort)((link_y_coord & 0x1e0) >> 5);

        byte floor2 = (byte)(t5 + kDungMap_Tab28[dung]);
        curp = roomp.offset + floor2 * 25;

        dungmap_var8 = dungmap_var7 = 0x40;

        byte lookfor = (byte)kDungMap_Tab25[dung];
        for (int j = 24; j >= 0; j--)
        {
            if (roomp.ptr[curp + j] != 0xf && roomp.ptr[curp + j] == lookfor)
                break;
            if ((short)(dungmap_var7 -= 0x10) < 0)
            {
                dungmap_var7 = 0x40;
                Ram.g_ram[0xFAA] -= 0x10;  // BYTE(dungmap_var8) -= 0x10
            }
        }

        sbyte floor3 = (sbyte)(dungmap_cur_floor - kDungMap_Tab28[dung]);
        dungmap_var8 += (ushort)(0x60 * floor3);
        dungmap_var8 += kDungMap_Tab24[0];
        overworld_map_state++;
        INIDISP_copy = 0;
        dungmap_init_state = 0;
    }

    // ========== Dungeon Map Input and Sprites ==========

    private static void DungeonMap_HandleInputAndSprites()
    {
        DungeonMap_HandleInput();
        DungeonMap_DrawSprites();
    }

    private static bool WantExitDungeonMap()
    {
        if (ItemHoldsX)
            return (filtered_joypad_H & 0x20) != 0 || FourthItem.MapPressed;  // Select
        else
            return (filtered_joypad_L & 0x40) != 0;  // X
    }

    private static void DungeonMap_HandleInput()
    {  // 8ae95b
        AsksForPlayers();
        if (WantExitDungeonMap() || LeavesMapWithB)
        {
            overworld_map_state += 2;
            dungmap_init_state = 0;
        }
        else
        {
            DungeonMap_HandleMovementInput();
        }
    }

    private static void DungeonMap_HandleMovementInput()
    {
        DungeonMap_HandleFloorSelect();
        if (dungmap_var2 != 0)
            DungeonMap_ScrollFloors();
    }

    private static void DungeonMap_HandleFloorSelect()
    {
        byte r2 = (byte)(kDungMap_Tab5[cur_palace_index_x2 >> 1] >> 4 & 0xf);
        byte r3 = (byte)(kDungMap_Tab5[cur_palace_index_x2 >> 1] & 0xf);
        if (r2 + r3 < 3 || dungmap_var2 != 0 || (joypad1H_last & 0xc) == 0) return;
        dungmap_cur_floor &= 0xff;
        ushort r6 = BitConverter.ToUInt16(Ram.g_ram, 6);
        if ((joypad1H_last & 8) != 0)
        {
            if (r2 - 1 == (byte)dungmap_cur_floor) return;
            dungmap_cur_floor++;
            r6 = (ushort)((r6 - 0x300) & 0xfff);
        }
        else
        {
            if ((byte)(-r3 + 1) == (byte)dungmap_cur_floor) return;
            dungmap_cur_floor -= 2;
            r6 = (ushort)((r6 + 0x600) & 0xfff);
        }
        DungeonMap_DrawFloorNumbersByRoom(r6, unchecked((ushort)~0x1000));
        DungeonMap_DrawBorderForRooms(r6, unchecked((ushort)~0x1000));
        DungeonMap_DrawDungeonLayout(r6);
        dungmap_var2++;
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(10), (ushort)joypad1H_last);
        int x = joypad1H_last >> 3 & 1;
        dungmap_var4 = (ushort)(BG2VOFS_copy2 + kDungMap_Tab26[x]);
        if (x == 0)
        {
            r6 = (ushort)((r6 - 0x300) & 0xfff);
            dungmap_cur_floor++;
        }
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(6), r6);
        nmi_subroutine_index = 8;
    }

    private static void DungeonMap_ScrollFloors()
    {
        int x = BitConverter.ToUInt16(Ram.g_ram, 10) >> 3 & 1;
        dungmap_var5 = (ushort)(dungmap_var5 + kDungMap_Tab39[x]);
        dungmap_var8 = (ushort)(dungmap_var8 + kDungMap_Tab39[x]);
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + kDungMap_Tab40[x]);
        if (BG2VOFS_copy2 == dungmap_var4)
            dungmap_var2 = 0;
    }

    private static void DungeonMap_DrawSprites()
    {  // 8aeab2
        int dung = cur_palace_index_x2 >> 1;
        byte r2 = (byte)(kDungMap_Tab5[dung] & 0xf);
        byte floor = (byte)(r2 + dung_cur_floor);

        int spr_pos = 0;
        byte r14 = 0;
        DungeonMap_DrawLinkPointing(spr_pos++, r2, floor);
        do
        {
            spr_pos = DungeonMap_DrawLocationMarker(spr_pos, r14);
            r14 += 1;
        } while (spr_pos != 9);
        spr_pos = DungeonMap_DrawBlinkingIndicator(spr_pos);
        spr_pos = DungeonMap_DrawBossIcon(spr_pos);
        spr_pos = DungeonMap_DrawFloorNumberObjects(spr_pos);
        DungeonMap_DrawFloorBlinker();
    }

    private static int OamBufAt(int spr_pos) => Oam.oam_buf + spr_pos * 4;  // &oam_buf[spr_pos]

    private static void DungeonMap_DrawLinkPointing(int spr_pos, byte r2, byte r3)
    {  // 8aeaf0
        int dung = cur_palace_index_x2 >> 1;
        byte t5 = (byte)kDungMap_Tab5[dung];
        if (4 - r2 >= 0)
        {
            r3 += (byte)(4 - r2);
            sbyte a = (sbyte)((t5 >> 4) - 4);
            if (a >= 0)
                r3 -= (byte)a;
        }
        Oam.SetOamPlain(OamBufAt(spr_pos), 0x19, (byte)(kDungMap_Tab33[r3] - 4), 0, (byte)(palette_swap_flag != 0 ? 0x30 : 0x3e), 2);
    }

    // Port: several players: a spot of each one's color where they are, around his place as the game works it out.
    private static void DungeonMap_DrawPlayers()
    {
        if (dungmap_var5 >= 256)   // (another floor is shown)
            return;
        var (hereX, hereY) = DungeonMap_CellOf(RoomStore.Here);
        Span<(float X, float Y)> at = stackalloc (float, float)[Partners.Count];
        for (int i = 0; i < at.Length; i++)
        {
            int room = Partners.RoomOf(i);
            var (x, y) = room == RoomStore.Here ? (hereX, hereY) : DungeonMap_CellOf(room);
            at[i] = Partners.MarkAt(i, dungmap_var3 + x - hereX + ((Partners.X(i) & 0x1e0) - (link_x_coord & 0x1e0) >> 5), dungmap_var5 + y - hereY + ((Partners.Y(i) & 0x1e0) - (link_y_coord & 0x1e0) >> 5));
        }
        Partners.MoveApart(at, 7);
        for (int i = at.Length - 1; i >= 0; i--)
            GameHost.Player.DrawPartnerMark(i, (int)MathF.Round(at[i].X) - 3, (int)MathF.Round(at[i].Y) - 3, small: true);
        // those who are elsewhere in this dungeon, on this floor
        foreach (var far in Partners.Elsewhere)
            if (far.Palace == (byte)cur_palace_index_x2 && far.Place is >= 0 and < 0x10000 && DungeonMap_CellOf(far.Place) is var (cx, cy) && cy < 80)
                GameHost.Player.DrawPartnerMark(Partners.Most + far.Player, dungmap_var3 + cx - hereX + ((far.X & 0x1e0) - (link_x_coord & 0x1e0) >> 5) - 3,
                    dungmap_var5 + cy - hereY + ((far.Y & 0x1e0) - (link_y_coord & 0x1e0) >> 5) - 3, small: true);
    }

    // A room's place on the floor Link is on, in pixels (as DungeonMap_DrawRoomMarkers finds his).
    private static (int X, int Y) DungeonMap_CellOf(int room)
    {
        room = DungeonMapRoom(room);
        MemBlk rooms = GetDungmapFloorLayout();
        int from = rooms.offset + (byte)((kDungMap_Tab5[cur_palace_index_x2 >> 1] & 0xf) + dung_cur_floor) * 25;
        for (int i = 0; i < 25; i++)
            if (rooms.ptr[from + i] == (byte)room)
                return (i % 5 * 16, i / 5 * 16);
        return (0, 80);
    }

    private static int DungeonMap_DrawBlinkingIndicator(int spr_pos)
    {  // 8aeb50
        if (Partners.On || Partners.Elsewhere.Count != 0)
        {
            DungeonMap_DrawPlayers();
            return spr_pos + 1;
        }
        Oam.SetOamPlain(OamBufAt(spr_pos), (byte)(dungmap_var3 - 3), (byte)(((dungmap_var5 < 256) ? dungmap_var5 : 0xf0) - 3), 0x34, kDungMap_Tab38[frame_counter >> 2 & 3], 0);
        return spr_pos + 1;
    }

    private static int DungeonMap_DrawLocationMarker(int spr_pos, ushort r14)
    {  // 8aeba8
        for (int i = 3; i >= 0; i--, spr_pos++)
        {
            byte r15 = (byte)(dungmap_var6 + kDungMap_Tab24[r14]);
            int fr = (frame_counter >> 2) & 1;
            if (((dungmap_var5 + 1) & 0xf0) == r15 + 1 && dungmap_var5 < 256)
                fr += 2;
            Oam.SetOamPlain(OamBufAt(spr_pos), (byte)(kDungMap_Tab29[i] + (dungmap_var3 & 0xf0)),
                (byte)(r15 + kDungMap_Tab30[i]),
                0, (byte)(kDungMap_Tab32[fr] | kDungMap_Tab31[i]), 2);
        }
        return spr_pos;
    }

    private static int DungeonMap_DrawFloorNumberObjects(int spr_pos)
    {  // 8aec0a
        byte r2 = (byte)(kDungMap_Tab5[cur_palace_index_x2 >> 1] >> 4 & 0xf);
        byte r3 = (byte)(kDungMap_Tab5[cur_palace_index_x2 >> 1] & 0xf);
        byte yv = 7;
        if (r2 + r3 != 8 && r2 < 4)
        {
            yv = 6;
            for (int i = 3; i != 0 && i != r2; i--)
                yv--;
            if (r3 >= 5)
            {
                for (int i = 5; i != r3 && r3 != 8; i++)
                    yv++;
            }
        }

        byte r4 = (byte)(kDungMap_Tab33[yv] + 1);
        r2--;
        r3 = (byte)-r3;
        do
        {
            byte left = sign8(r2) ? (byte)0x1c : kDungMap_Tab34[r2], right = sign8(r2) ? kDungMap_Tab34[r2 ^ 0xff] : (byte)0x1d;
            if (GameCode.Has(CodeDifference.PalFloorNames))
                (left, right) = DungeonMap_FloorBoxPal(r2);
            Oam.SetOamPlain(OamBufAt(spr_pos + 0), 0x30, r4, left, 0x3d, 0);
            Oam.SetOamPlain(OamBufAt(spr_pos + 1), 0x38, r4, right, 0x3d, 0);
            r4 += 16;
            spr_pos += 2;
        } while (r2-- != r3);
        return spr_pos;
    }

    private static void DungeonMap_DrawFloorBlinker()
    {  // 8aeccf
        byte floor = (byte)dungmap_cur_floor;
        byte t5 = (byte)kDungMap_Tab5[cur_palace_index_x2 >> 1];
        byte flag = (byte)(((t5 >> 4 & 0xf) + (t5 & 0xf) != 1) ? 1 : 0);
        floor -= flag;
        byte r0;
        byte i = flag;
        do
        {
            r0 = (byte)(floor + (t5 & 0xf));
            sbyte a = (sbyte)(4 - (t5 & 0xf));
            if (a >= 0)
            {
                r0 += (byte)a;
                a = (sbyte)((t5 >> 4) - 4);
                if (a >= 0)
                    r0 -= (byte)a;
            }
            floor += 1;
        } while (i-- != 0);
        if ((frame_counter & 0x10) == 0)
            return;
        byte y = (byte)(kDungMap_Tab33[r0] - 4);
        do
        {
            byte x = 40;
            int spr_pos = 0x40 + kDungMap_Tab35[flag];
            for (int ii = 3; ii >= 0; ii--, spr_pos++)
            {
                byte t = (byte)(0x3d | (ii != 0 ? 0 : 0x40));
                Oam.SetOamPlain(OamBufAt(spr_pos + 0), x, (byte)(y + flag * 16 + 0), kDungMap_Tab36[ii], t, 0);
                Oam.SetOamPlain(OamBufAt(spr_pos + 4), x, (byte)(y + flag * 16 + 8), kDungMap_Tab36[ii], (byte)(t | 0x80), 0);
                x += 8;
            }
        } while (flag-- != 0);
    }

    private static int DungeonMap_DrawBossIcon(int spr_pos)
    {  // 8aede4
        int dung = cur_palace_index_x2 >> 1;
        if ((Get_save_dung_info(kDungMap_Tab25[dung]) & 0x800) != 0 || (link_compass & Ram.kUpperBitmasks[dung]) == 0 || kDungMap_Tab28[dung] < 0)
            return spr_pos;
        spr_pos = DungeonMap_DrawBossIconByFloor(spr_pos);
        if ((frame_counter & 0xf) >= 10)
            return spr_pos;
        ushort xy = (ushort)kDungMap_Tab37[dung];
        Oam.SetOamPlain(OamBufAt(spr_pos), (byte)((xy >> 8) + dungmap_var7 + 0x90), (byte)((dungmap_var8 < 256) ? xy + dungmap_var8 : 0xf0), 0x31, 0x33, 0);
        return spr_pos + 1;
    }

    private static int DungeonMap_DrawBossIconByFloor(int spr_pos)
    {  // 8aee95
        int dung = cur_palace_index_x2 >> 1;
        byte t5 = (byte)kDungMap_Tab5[dung];
        byte r2 = (byte)(t5 & 0xf);
        byte r3 = (byte)(r2 + kDungMap_Tab28[dung]);
        if (4 - r2 >= 0)
        {
            r3 += (byte)(4 - r2);
            sbyte a = (sbyte)((t5 >> 4) - 4);
            if (a >= 0)
                r3 -= (byte)a;
        }
        if (GameHost.Menus.DrawsFloorBoss(dung, 0x4c, kDungMap_Tab33[r3]))   // port: a mod's picture of him
            return spr_pos;
        if ((frame_counter & 0xf) >= 10)
            return spr_pos;
        Oam.SetOamPlain(OamBufAt(spr_pos), 0x4c, kDungMap_Tab33[r3], 0x31, 0x33, 0);
        return spr_pos + 1;
    }

    private static void DungMap_4()
    {
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + dungmap_var4);
        dungmap_var5 = (ushort)(dungmap_var5 - dungmap_var4);
        if (--bottle_menu_expand_row == 0)
            overworld_map_state--;
    }

    private static void DungMap_LightenUpMap()
    {
        if (++INIDISP_copy == 0xf)
            overworld_map_state++;
    }

    private static void DungMap_Backup()
    {
        if (--INIDISP_copy != 0) return;
        MOSAIC_copy = 3;
        mapbak_HDMAEN = HDMAEN_copy;
        EnableForceBlank();
        overworld_map_state++;
        dungmap_init_state = 0;
        COLDATA_copy0 = 0x20;
        COLDATA_copy1 = 0x40;
        COLDATA_copy2 = 0x80;
        link_dma_graphics_index = 0x250;
        Array.Copy(Ram.g_ram, Ram.main_palette_buffer_offset, Ram.g_ram, Ram.mapbak_palette_offset, 512);
        mapbak_bg1_x_offset = bg1_x_offset;
        mapbak_bg1_y_offset = bg1_y_offset;
        bg1_x_offset = 0;
        bg1_y_offset = 0;
        mapbak_BG1HOFS_copy2 = BG1HOFS_copy2;
        mapbak_BG2HOFS_copy2 = BG2HOFS_copy2;
        mapbak_BG1VOFS_copy2 = BG1VOFS_copy2;
        mapbak_BG2VOFS_copy2 = BG2VOFS_copy2;
        BG1HOFS_copy2 = BG1VOFS_copy2 = 0;
        BG2HOFS_copy2 = BG2VOFS_copy2 = 0;
        BG3HOFS_copy2 = BG3VOFS_copy2 = 0;
        mapbak_CGWSEL = WORD(Ram.g_ram, 0x99);
        CGWSEL_copy = 0x02;
        CGADSUB_copy = 0x20;
        for (int i = 0; i < 2048; i++)
            Set_messaging_buf(i, 0x300);
        sound_effect_2 = 16;
        music_control = 0xf2;
    }

    private static void DungMap_FadeMapToBlack()
    {
        if (--INIDISP_copy != 0) return;
        EnableForceBlank();
        overworld_map_state++;
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x99), mapbak_CGWSEL);
        BG1HOFS_copy2 = mapbak_BG1HOFS_copy2;
        BG2HOFS_copy2 = mapbak_BG2HOFS_copy2;
        BG1VOFS_copy2 = mapbak_BG1VOFS_copy2;
        BG2VOFS_copy2 = mapbak_BG2VOFS_copy2;
        BG3VOFS_copy2 = BG3HOFS_copy2 = 0;
        bg1_x_offset = mapbak_bg1_x_offset;
        bg1_y_offset = mapbak_bg1_y_offset;
        flag_update_cgram_in_nmi++;
    }

    private static void DungeonMap_RecoverGFX()
    {
        byte hdmaen_bak = HDMAEN_copy;
        HDMAEN_copy = 0;
        EraseTileMaps_normal();
        TM_copy = mapbak_TM;
        TS_copy = mapbak_TS;
        main_tile_theme_index = mapbak_main_tile_theme_index;
        sprite_graphics_index = mapbak_sprite_graphics_index;
        aux_tile_theme_index = mapbak_aux_tile_theme_index;
        InitializeTilesets();
        overworld_palette_aux_or_main = 0;
        hud_palette = 0;
        Hud.Hud_Rebuild();
        overworld_screen_transition = 0;
        dung_cur_quadrant_upload = 0;
        do
        {
            WaterFlood_BuildOneQuadrantForVRAM();
            NMI_UploadTilemap();
            Dungeon_PrepareNextRoomQuadrantUpload();
            NMI_UploadTilemap();
        } while (dung_cur_quadrant_upload != 0x10);
        nmi_subroutine_index = 0;
        subsubmodule_index = 0;
        HDMAEN_copy = hdmaen_bak;
        Array.Copy(Ram.g_ram, Ram.mapbak_palette_offset, Ram.g_ram, Ram.main_palette_buffer_offset, 512);
        COLDATA_copy0 |= overworld_fixed_color_plusminus;
        COLDATA_copy1 |= overworld_fixed_color_plusminus;
        COLDATA_copy2 |= overworld_fixed_color_plusminus;
        sound_effect_2 = 16;
        music_control = 0xf3;
        RecoverPegGFXFromMapping();
        flag_update_cgram_in_nmi++;
        overworld_map_state++;
        INIDISP_copy = 0;
        nmi_disable_core_updates = 0;
    }

    public static void ToggleStarTilesAndAdvance()
    {
        Dungeon_RestoreStarTileChr();
        overworld_map_state++;
    }

    private static void DungMap_RestoreOld()
    {
        OrientLampLightCone();
        if (++INIDISP_copy != 0xf) return;
        main_module_index = saved_module_for_menu;
        submodule_index = 0;
        overworld_map_state = 0;
        subsubmodule_index = 0;
        INIDISP_copy = 0xf;
        HDMAEN_copy = mapbak_HDMAEN;
    }

    // ========== Text Rendering ==========

    public static void RenderText()
    {
        if (JapaneseText.On) { JapaneseText.RenderText(); return; }   // Japan 1.0: its own engine (0E:EE10)
        Action[] kMessaging_Text = { Text_Initialize, Text_Render, RenderText_PostDeathSaveOptions };
        kMessaging_Text[messaging_module]();
    }

    public static void RenderText_PostDeathSaveOptions()
    {
        if (JapaneseText.On) { JapaneseText.RenderText_PostDeathSaveOptions(); return; }   // Japan 1.0: 0E:EE25
        dialogue_message_index = 3;
        Text_Initialize_initModuleStateLoop();
        text_msgbox_topleft = 0x61e8;
        text_render_state = 2;
        for (int i = 0; i < 5; i++)
            Text_Render();
    }

    private static void Text_Initialize()
    {
        if (main_module_index == 20)
            ResetHUDPalettes4and5();
        Attract_DecompressStoryGFX();
        Text_Initialize_initModuleStateLoop();
    }

    private static void Text_Initialize_initModuleStateLoop()
    {
        for (int i = 0; i < 32; i++)
            Ram.g_ram[0x1CD0 + i] = (byte)kText_InitializationData[i]; // text_msgbox_topleft_copy area
        Text_InitVwfState();
        RenderText_SetDefaultWindowPosition();
        text_tilemap_cur = 0x3980;
        Text_LoadCharacterBuffer();
        for (int i = 0; i < 0x7e0 / 2; i++)
            Set_messaging_buf(i, 0);
        nmi_subroutine_index = 2;
        nmi_disable_core_updates = 2;
    }

    private static void Text_InitVwfState()
    {
        vwf_curline = 0;
        vwf_flag_next_line = 0;
        vwf_var1 = 0;
        vwf_line_ptr = 0;
    }

    /// <summary>port: the first code of the text's dictionary, its words before the letters.</summary>
    internal static int DictionaryStart => kTextDictBase;

    /// <summary>port: what a code of a text is: a letter, or a command, with a byte of its own or not, that goes to another line or not.</summary>
    internal static (bool Command, bool Value, bool EndsLine) ReadCode(byte a, byte next)
    {
        uint cmd = Text_DecodeCmd(a, next);
        int k = TEXTCMD_CMD(cmd);
        return (k != kTextCmd_IsLetter, TEXTCMD_MULTIBYTE(cmd), k is kTextCmd_1 or kTextCmd_2 or kTextCmd_3 or kTextCmd_Scroll or kTextCmd_Clear);
    }

    private static uint Text_DecodeCmd(byte a, byte nextByte)
    {
        if (DialogueAlphabets.RomEuropeanCodes)
        {
            // port: a European version's own codes, as its code reads them (France 0C:D83B)
            int k = a - DialogueAlphabets.RomEuropeanCommandStart;
            if (k < 0)
                return TEXTCMD_MK(a, kTextCmd_IsLetter, 0);
            if (k >= kTextCmd_RomEuropean.Length)   // one of the mods' letters (0x88 + letter: drawn as 0x80 + letter)
                return TEXTCMD_MK(ExtFont.Current != null ? a - 8 : 26, kTextCmd_IsLetter, 0);
            return DialogueAlphabets.RomEuropeanCommands[k].HasValue
                ? TEXTCMD_MK(nextByte, kTextCmd_RomEuropean[k], 1)
                : TEXTCMD_MK(0, kTextCmd_RomEuropean[k], 0);
        }
        if ((Env.dialogue_flags & 1) == 0)
        {
            if (a < kTextCommandStart_US)
                return TEXTCMD_MK(a, kTextCmd_IsLetter, 0);
            if (a >= 0x80)
                return TEXTCMD_MK(ExtFont.Current != null ? a : 26, kTextCmd_IsLetter, 0);   // port: the mods' letters
            ReadOnlySpan<byte> kText_CommandLengths_US = [0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0];
            if (kText_CommandLengths_US[a - kTextCommandStart_US] != 0)
                return TEXTCMD_MK(nextByte, a - kTextCommandStart_US, 1);
            else
                return TEXTCMD_MK(0, a - kTextCommandStart_US, 0);
        }
        else
        {
            if (a < 0x7f)
                return TEXTCMD_MK(a, kTextCmd_IsLetter, 0);
            ReadOnlySpan<byte> kReturns_Simple = [
                (byte)TEXTCMD_MK(0, kTextCmd_EndMessage, 0),
                (byte)TEXTCMD_MK(0, kTextCmd_Scroll, 0),
                (byte)TEXTCMD_MK(0, kTextCmd_Waitkey, 0),
                (byte)TEXTCMD_MK(0, kTextCmd_1, 0),
                (byte)TEXTCMD_MK(0, kTextCmd_2, 0),
                (byte)TEXTCMD_MK(0, kTextCmd_3, 0),
                (byte)TEXTCMD_MK(0, kTextCmd_Name, 0),
                (byte)TEXTCMD_MK(0, kTextCmd_Name, 0),
            ];
            if (a < 0x87)
                return kReturns_Simple[a - 0x7f];
            if (a >= 0x88)   // port: one of the mods' letters (0x88 + letter: drawn as 0x80 + letter)
                return TEXTCMD_MK(ExtFont.Current != null ? a - 8 : 26, kTextCmd_IsLetter, 0);
            a = nextByte;
            switch (a >> 4)
            {
                case 0: return TEXTCMD_MK(a & 0xF, kTextCmd_Wait, 1);
                case 1: return TEXTCMD_MK(a & 0xF, kTextCmd_Color, 1);
                case 2: return TEXTCMD_MK(a & 0xF, kTextCmd_Number, 1);
                case 3: return TEXTCMD_MK(a & 0xF, kTextCmd_Speed, 1);
                case 4: return TEXTCMD_MK(45, kTextCmd_Sound, 1);
                case 8:
                {
                    ReadOnlySpan<uint> kReturns_Ext = [
                        TEXTCMD_MK(0, kTextCmd_Choose, 1), TEXTCMD_MK(0, kTextCmd_Choose2, 1),
                        TEXTCMD_MK(0, kTextCmd_Choose3, 1), TEXTCMD_MK(0, kTextCmd_Selchg, 1),
                        TEXTCMD_MK(0, kTextCmd_Item, 1), TEXTCMD_MK(0, kTextCmd_NextPic, 1),
                        TEXTCMD_MK(2, kTextCmd_Window, 1), TEXTCMD_MK(0, kTextCmd_Position, 1),
                        TEXTCMD_MK(1, kTextCmd_Position, 1),
                    ];
                    return kReturns_Ext[a - 0x80];
                }
                default:
                    return TEXTCMD_MK(26, kTextCmd_IsLetter, 0);
            }
        }
    }

    private static void Text_LoadCharacterBuffer()
    {
        if (ParallelWorlds.On) ParallelWorlds.MessageStarts();
        MemBlk dictionary = FindIndexInMemblk(Env.dialogue_blk, 0);
        MemBlk dialogue = FindIndexInMemblk(Env.dialogue_blk, 1);
        byte[] custom = GameHost.Story.CustomMessageText(dialogue_message_index) ?? SeriesNames.Text(dialogue_message_index);
        MemBlk text_str = custom != null
            ? new MemBlk(custom, 0, custom.Length - 1)   // port: a mod's text (last byte: room for the next-byte read)
            : FindIndexInMemblk(dialogue, dialogue_message_index);
        int srcOff = text_str.offset;
        int srcEnd = srcOff + text_str.size;
        int dstOff = 0;
        while (srcOff < srcEnd)
        {
            byte c = text_str.ptr[srcOff++];
            if (custom != null && c == DialogueAlphabets.ModLetterMark)
            {
                // Port: a mod's text: its mark then a letter of ExtFont (0x80 | letter in the buffer; in the new codes,
                // where 0x80-0x87 are commands, 0x88 + letter).
                int x = text_str.ptr[srcOff++];
                Ram.g_ram[messaging_text_buffer_offset + dstOff++] = (byte)(DialogueAlphabets.NewFormat || DialogueAlphabets.RomEuropeanCodes ? 0x88 + x : 0x80 | x);
                continue;
            }
            if (c >= kTextDictBase)
            {
                MemBlk blk = FindIndexInMemblk(dictionary, c - kTextDictBase);
                Array.Copy(blk.ptr, blk.offset, Ram.g_ram, messaging_text_buffer_offset + dstOff, blk.size);
                dstOff += blk.size;
                continue;
            }
            uint cmd = Text_DecodeCmd(c, text_str.ptr[srcOff]);
            switch (TEXTCMD_CMD(cmd))
            {
                case kTextCmd_Name:
                    dstOff = Text_WritePlayerName(dstOff);
                    break;
                case kTextCmd_Window:
                    text_render_state = (byte)TEXTCMD_PARAM(cmd);
                    break;
                case kTextCmd_Number:
                {
                    byte tt = (byte)TEXTCMD_PARAM(cmd);
                    byte v = Get_dialogue_number(tt >> 1);
                    if ((tt & 1) != 0 && PondGifts.Hundreds(tt >> 1) is > 0 and var h)   // port: the pond's big gifts, three digits
                        Ram.g_ram[messaging_text_buffer_offset + dstOff++] = (byte)(0x34 + h);
                    Ram.g_ram[messaging_text_buffer_offset + dstOff++] = (byte)(0x34 + ((tt & 1) != 0 ? v >> 4 : v & 0xf));
                    break;
                }
                case kTextCmd_Position:
                    text_msgbox_topleft = kText_Positions[TEXTCMD_PARAM(cmd)];
                    break;
                case kTextCmd_Color:
                    text_tilemap_cur = (ushort)(((0x387F & 0xe300) | 0x180) | (TEXTCMD_PARAM(cmd) << 10) & 0x3c00);
                    break;
                default:
                    Ram.g_ram[messaging_text_buffer_offset + dstOff++] = c;
                    if (TEXTCMD_MULTIBYTE(cmd))
                        Ram.g_ram[messaging_text_buffer_offset + dstOff++] = text_str.ptr[srcOff];
                    break;
            }
            srcOff += TEXTCMD_MULTIBYTE(cmd) ? 1 : 0;
        }
        Ram.g_ram[messaging_text_buffer_offset + dstOff] = 0x7f;
        dialogue_msg_read_pos = 0;
    }

    private static int Text_WritePlayerName(int dstOff)
    {
        byte slot = (byte)srm_var1;
        int offs = ((slot >> 1) - 1) * 0x500;
        int p = messaging_text_buffer_offset + dstOff;
        for (int i = 0; i < 6; i++)
        {
            int pp = 0x3d9 + offs + i * 2;
            // srm_var1 == 0 (state loaded without the file select): the C reads before the start of the
            // calloc'd SRAM buffer (undefined behavior, heap bytes). Read zeros there.
            ushort a = pp >= 0 ? BitConverter.ToUInt16(Env.sram, pp) : (ushort)0;
            Ram.g_ram[p + i] = Text_FilterPlayerNameCharacters((byte)(a & 0xf | (a >> 1) & 0xf0));
        }
        int len = 6;
        while (len != 0 && Ram.g_ram[p + len - 1] == 0x59)
            len--;
        return dstOff + len;
    }

    internal static byte Text_FilterPlayerNameCharacters(byte a)
    {
        // port: a version's own codes (VersionTables: the France one's 8CD969): from where its name letters are
        // past the alphabet's order and what to take away, its three letters kept elsewhere (I, i, ?)
        byte[] f = VersionTables.Bytes("kNameFilter", kNameFilter_Own);
        if (a >= 0x5f)
        {
            if (a >= f[0]) a -= f[1];
            else if (a == f[2]) a = 8;
            else if (a == f[3]) a = 0x22;
            else if (a == f[4]) a = 0x3e;
        }
        return a;
    }

    internal static readonly byte[] kNameFilter_Own = { 0x76, 0x42, 0x5f, 0x60, 0x61 };

    private static void Text_Render()
    {
        Action[] kText_Render_funcs = {
            RenderText_Draw_Border, RenderText_Draw_BorderIncremental,
            RenderText_Draw_CharacterTilemap, RenderText_Draw_MessageCharacters,
            RenderText_Draw_Finish,
        };
        kText_Render_funcs[text_render_state]();
    }

    private static void RenderText_Draw_Border()
    {
        RenderText_DrawBorderInitialize();
        int d = 0;
        d = RenderText_DrawBorderRow(d, 0);
        for (int i = 0; i != 6; i++)
            d = RenderText_DrawBorderRow(d, 6);
        d = RenderText_DrawBorderRow(d, 12);
        nmi_load_bg_from_vram = 1;
        text_render_state = 2;
    }

    private static void RenderText_Draw_BorderIncremental()
    {
        nmi_load_bg_from_vram = 1;
        byte a = text_incremental_state;
        int d = 0;
        if (a != 0) a = (byte)((a < 7) ? 1 : 2);
        switch (a)
        {
            case 0:
                RenderText_DrawBorderInitialize();
                d = RenderText_DrawBorderRow(d, 0);
                text_incremental_state++;
                break;
            case 1:
                d = RenderText_DrawBorderRow(d, 6);
                text_incremental_state++;
                break;
            case 2:
                text_render_state = 2;
                d = RenderText_DrawBorderRow(d, 12);
                text_incremental_state++;
                break;
        }
    }

    private static void RenderText_Draw_CharacterTilemap()
    {
        Text_BuildCharacterTilemap();
        text_render_state++;
    }

    private static void RenderText_Draw_MessageCharacters()
    {
    RESTART:
        byte curByte = Get_messaging_text_buffer((int)dialogue_msg_read_pos);
        byte nextByte = Get_messaging_text_buffer((int)dialogue_msg_read_pos + 1);
        uint cmd = Text_DecodeCmd(curByte, nextByte);
        bool commandDone = false;
        switch (TEXTCMD_CMD(cmd))
        {
            case kTextCmd_IsLetter:
                if (vwf_line_speed_cur >= 2) { vwf_line_speed_cur--; break; }
                VWF_RenderSingle(TEXTCMD_PARAM(cmd));
                dialogue_msg_read_pos += (ushort)(1 + (TEXTCMD_MULTIBYTE(cmd) ? 1 : 0));
                if (vwf_line_speed_cur == 0) goto RESTART;
                break;
            case kTextCmd_NextPic:
                if (main_module_index == 20) { LoadGfx.PaletteFilterHistory(); if (Ram.g_ram[0xC007] == 0) commandDone = true; }
                else commandDone = true;
                break;
            case kTextCmd_Choose: RenderText_Draw_Choose2LowOr3(); break;
            case kTextCmd_Item: RenderText_Draw_ChooseItem(); break;
            case kTextCmd_ScrollSpd: dialogue_scroll_speed = (byte)TEXTCMD_PARAM(cmd); commandDone = true; break;
            case kTextCmd_Selchg: RenderText_Draw_Choose2HiOr3(); break;
            case kTextCmd_Choose3: RenderText_Draw_Choose3(); break;
            case kTextCmd_Choose2: RenderText_Draw_Choose1Or2(); break;
            case kTextCmd_Scroll: if (RenderText_Draw_Scroll()) commandDone = true; break;
            case kTextCmd_1: case kTextCmd_2: case kTextCmd_3:
                vwf_curline = kVWF_RowPositions[TEXTCMD_CMD(cmd) - kTextCmd_1];
                vwf_flag_next_line = 1;
                commandDone = true;
                break;
            case kTextCmd_Wait:
                switch ((joypad1L_last & 0x80) != 0 ? 1 : text_wait_countdown)
                {
                    case 0: text_wait_countdown = (ushort)(VersionTables.Words("kText_WaitDurations", kText_WaitDurations)[TEXTCMD_PARAM(cmd)] - 1); break;
                    case 1: Ram.g_ram[0x1CE0] = 0; commandDone = true; break; // BYTE(text_wait_countdown) = 0
                    default: text_wait_countdown--; break;
                }
                break;
            case kTextCmd_Sound: sound_effect_2 = (byte)TEXTCMD_PARAM(cmd); commandDone = true; break;
            case kTextCmd_Speed: vwf_line_speed = vwf_line_speed_cur = (byte)TEXTCMD_PARAM(cmd); commandDone = true; break;
            case kTextCmd_Clear:   // port: in none of the game's texts; the box emptied, back to its first line
                Array.Clear(Ram.g_ram, messaging_buf_offset, 0x7e0);
                vwf_curline = 0;
                vwf_flag_next_line = 1;
                commandDone = true;
                break;
            case kTextCmd_Waitkey:
                if (text_wait_countdown2 != 0) { if (--text_wait_countdown2 == 1) sound_effect_2 = 36; }
                else if (((filtered_joypad_H | filtered_joypad_L) & 0xc0) != 0) { text_wait_countdown2 = 28; commandDone = true; }
                break;
            case kTextCmd_EndMessage:
                if (text_wait_countdown2 != 0) { if (--text_wait_countdown2 == 1) sound_effect_2 = 36; }
                else if ((filtered_joypad_H | filtered_joypad_L) != 0) { text_render_state = 4; text_wait_countdown2 = 28; }
                break;
        }
        if (commandDone)
            dialogue_msg_read_pos += (ushort)(1 + (TEXTCMD_MULTIBYTE(cmd) ? 1 : 0));
        nmi_subroutine_index = 2;
        nmi_disable_core_updates = 2;
    }

    private static void RenderText_Draw_Finish()
    {
        if (ParallelWorlds.On) ParallelWorlds.MessageEnds();
        RenderText_DrawBorderInitialize();
        Set_vram_upload_data(0, swap16(text_msgbox_topleft_copy));
        Set_vram_upload_data(1, 0x2E42);
        Set_vram_upload_data(2, 0x387F);
        Set_vram_upload_data(3, 0xffff);
        nmi_load_bg_from_vram = 1;
        messaging_module = 0;
        submodule_index = 0;
        main_module_index = saved_module_for_menu;
    }

    private static void VWF_RenderSingle(int c)
    {
        if (c != 0x59) sound_effect_2 = 12;
        vwf_line_speed_cur = vwf_line_speed;
        if (vwf_flag_next_line != 0)
        {
            vwf_line_ptr = kVWF_RenderCharacter_renderPos[vwf_curline >> 1];
            vwf_var1 = kVWF_RenderCharacter_linePositions[vwf_curline >> 1];
            vwf_flag_next_line = 0;
        }
        MemBlk fontBlk = FindIndexInMemblk(Env.dialogue_font_blk, 0);
        MemBlk widthBlk = FindIndexInMemblk(Env.dialogue_font_blk, 1);
        byte width;
        int fontBase, fontBase2;
        if (c >= 0x80 && ExtFont.Current is { } ext)
        {
            // Port: one of the mods' letters (ExtFont): the same drawing, from its tiles.
            fontBlk = new MemBlk(ext.Tiles, 0, ext.Tiles.Length);
            width = ext.Widths[c - 0x80];
            fontBase = (c - 0x80) * 32;
            fontBase2 = fontBase + 16;
        }
        else
        {
            width = widthBlk.ptr[widthBlk.offset + c];
            int glyph = (c & 0x70) * 2 + (c & 0xf);
            fontBase = fontBlk.offset + glyph * 16;
            fontBase2 = fontBlk.offset + (glyph + 16) * 16;
        }
        System.Diagnostics.Debug.Assert(width <= 8);
        int i2 = (int)vwf_var1++;
        byte arrval = Get_vwf_arr(i2);
        Set_vwf_arr(i2 + 1, (byte)(arrval + width));
        int r0 = arrval * 2;
        for (int ii = 0; ii < 16; ii += 2)
        {
            ushort r4 = BitConverter.ToUInt16(fontBlk.ptr, fontBase + ii);
            int y2 = r0 + vwf_line_ptr;
            int xx = (y2 & 0xff0) + ii;
            y2 = (y2 >> 1) & 7;
            byte r3 = width;
            do
            {
                int bufIdx = messaging_buf_offset + xx;
                if ((r4 & 0x0080) != 0) Ram.g_ram[bufIdx] ^= kVWF_RenderCharacter_setMasks[y2];
                else Ram.g_ram[bufIdx] &= (byte)~kVWF_RenderCharacter_setMasks[y2];
                if ((r4 & 0x8000) != 0) Ram.g_ram[bufIdx + 1] ^= kVWF_RenderCharacter_setMasks[y2];
                else Ram.g_ram[bufIdx + 1] &= (byte)~kVWF_RenderCharacter_setMasks[y2];
                r4 = (ushort)((r4 & ~0x8080) << 1);
            } while (--r3 != 0 && ++y2 != 8);
            xx += 16;
            if (r4 != 0)
            {
                int bufIdx = messaging_buf_offset + xx;
                BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(bufIdx), r4);
            }
        }
        ushort r8 = (ushort)(vwf_line_ptr + 0x150);

        for (int ii = 0; ii < 16; ii += 2)
        {
            ushort r4 = BitConverter.ToUInt16(fontBlk.ptr, fontBase2 + ii);
            int y2 = r8 + r0;
            int xx = (y2 & 0xff0) + ii;
            y2 = (y2 >> 1) & 7;
            byte r3 = width;
            do
            {
                int bufIdx = messaging_buf_offset + xx;
                if ((r4 & 0x0080) != 0) Ram.g_ram[bufIdx] ^= kVWF_RenderCharacter_setMasks[y2];
                else Ram.g_ram[bufIdx] &= (byte)~kVWF_RenderCharacter_setMasks[y2];
                if ((r4 & 0x8000) != 0) Ram.g_ram[bufIdx + 1] ^= kVWF_RenderCharacter_setMasks[y2];
                else Ram.g_ram[bufIdx + 1] &= (byte)~kVWF_RenderCharacter_setMasks[y2];
                r4 = (ushort)((r4 & ~0x8080) << 1);
            } while (--r3 != 0 && ++y2 != 8);
            xx += 16;
            if (r4 != 0) BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(messaging_buf_offset + xx), r4);
        }
    }

    // ========== Choice / Selection handlers ==========

    private static void RenderText_Draw_Choose2LowOr3()
    {
        if (text_wait_countdown2 != 0) { if (--text_wait_countdown2 == 1) sound_effect_2 = 36; }
        else if (((filtered_joypad_H | filtered_joypad_L) & 0xc0) != 0) { sound_effect_1 = 43; text_render_state = 4; }
        else if ((filtered_joypad_H & 12) != 0)
        {
            int t = (filtered_joypad_H & 8) != 0 ? 0 : 1;
            if (choice_in_multiselect_box == t) return;
            choice_in_multiselect_box = (byte)t;
            sound_effect_2 = 32;
            dialogue_message_index = (ushort)(t + 1);
            Text_LoadCharacterBuffer();
            Text_InitVwfState();
        }
    }

    private static void RenderText_Draw_ChooseItem()
    {
        if (text_wait_countdown2 != 0) { if (--text_wait_countdown2 == 1) RenderText_FindYItem_Next(); }
        else if (((filtered_joypad_H | filtered_joypad_L) & 0xc0) != 0) { text_render_state = 4; }
        else
        {
            if ((filtered_joypad_H & 5) != 0) { choice_in_multiselect_box++; }
            else if ((filtered_joypad_H & 10) != 0) { choice_in_multiselect_box--; RenderText_FindYItem_Previous(); RenderText_Refresh(); return; }
            RenderText_FindYItem_Next();
            RenderText_Refresh();
        }
    }

    private static void RenderText_FindYItem_Previous()
    {
        for (;;)
        {
            byte x = choice_in_multiselect_box;
            if (sign8(x)) choice_in_multiselect_box = x = 31;
            if (x != 15 && (Ram.g_ram[0xF340 + x] != 0 || (x == 32 && Ram.g_ram[0xF340 + x + 1] != 0)))
                break;
            choice_in_multiselect_box--;
        }
        RenderText_DrawSelectedYItem();
    }

    private static void RenderText_FindYItem_Next()
    {
        for (;;)
        {
            byte x = choice_in_multiselect_box;
            if (x >= 32) choice_in_multiselect_box = x = 0;
            if (x != 15 && (Ram.g_ram[0xF340 + x] != 0 || (x == 32 && Ram.g_ram[0xF340 + x + 1] != 0)))
                break;
            choice_in_multiselect_box++;
        }
        RenderText_DrawSelectedYItem();
    }

    private static void RenderText_DrawSelectedYItem()
    {  // 8ece14
        int item = choice_in_multiselect_box;
        ushort[] p = Hud.Hud_GetItemBoxPtr(item);
        int pi = ((item == 3 || item == 32) ? 1 : Ram.g_ram[0xF340 + item]) * 4;  // (&link_item_bow)[item]
        int vwf300 = 0x1300;
        Ram.g_ram[vwf300 + 0xc2] = (byte)p[pi]; Ram.g_ram[vwf300 + 0xc3] = (byte)(p[pi] >> 8);
        Ram.g_ram[vwf300 + 0xc4] = (byte)p[pi + 1]; Ram.g_ram[vwf300 + 0xc5] = (byte)(p[pi + 1] >> 8);
        Ram.g_ram[vwf300 + 0xec] = (byte)p[pi + 2]; Ram.g_ram[vwf300 + 0xed] = (byte)(p[pi + 2] >> 8);
        Ram.g_ram[vwf300 + 0xee] = (byte)p[pi + 3]; Ram.g_ram[vwf300 + 0xef] = (byte)(p[pi + 3] >> 8);
    }

    private static void RenderText_Draw_Choose2HiOr3()
    {
        if (text_wait_countdown2 != 0) { if (--text_wait_countdown2 == 1) sound_effect_2 = 36; }
        else if (((filtered_joypad_H | filtered_joypad_L) & 0xc0) != 0) { sound_effect_1 = 43; text_render_state = 4; }
        else if ((filtered_joypad_H & 12) != 0)
        {
            int t = (filtered_joypad_H & 8) != 0 ? 0 : 1;
            if (choice_in_multiselect_box == t) return;
            choice_in_multiselect_box = (byte)t;
            sound_effect_2 = 32;
            dialogue_message_index = (ushort)(t + 11);
            Text_LoadCharacterBuffer();
            Text_InitVwfState();
        }
    }

    private static void RenderText_Draw_Choose3()
    {
        byte y;
        if (text_wait_countdown2 != 0) { if (--text_wait_countdown2 == 1) sound_effect_2 = 36; }
        else if (((y = (byte)(filtered_joypad_L & 0xc0 | filtered_joypad_H)) & 0xd0) != 0) { sound_effect_1 = 43; text_render_state = 4; }
        else if ((y & 12) != 0)
        {
            int choice = choice_in_multiselect_box;
            if ((y & 8) != 0) choice = (choice == 0) ? 2 : choice - 1;
            else choice = (choice == 2) ? 0 : choice + 1;
            choice_in_multiselect_box = (byte)choice;
            sound_effect_2 = 32;
            dialogue_message_index = (ushort)(choice + 6);
            Text_LoadCharacterBuffer();
            Text_InitVwfState();
        }
    }

    private static void RenderText_Draw_Choose1Or2()
    {
        byte y;
        if (text_wait_countdown2 != 0) { if (--text_wait_countdown2 == 1) sound_effect_2 = 36; }
        else if (((y = (byte)(filtered_joypad_L & 0xc0 | filtered_joypad_H)) & 0xd0) != 0) { sound_effect_1 = 43; text_render_state = 4; }
        else if ((y & 12) != 0)
        {
            int t = (y & 8) != 0 ? 0 : 1;
            if (choice_in_multiselect_box == t) return;
            choice_in_multiselect_box = (byte)t;
            sound_effect_2 = 32;
            dialogue_message_index = (ushort)(t + 9);
            Text_LoadCharacterBuffer();
            Text_InitVwfState();
        }
    }

    private static bool RenderText_Draw_Scroll()
    {
        byte r2 = dialogue_scroll_speed;
        do
        {
            for (int i = 0; i < 0x7e0; i += 16)
            {
                int pbase = messaging_buf_offset + i;
                for (int j = 0; j < 7; j++)
                    BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(pbase + j * 2), BitConverter.ToUInt16(Ram.g_ram, pbase + (j + 1) * 2));
                BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(pbase + 7 * 2), BitConverter.ToUInt16(Ram.g_ram, pbase + 168 * 2));
            }
            for (int i = 0x34f; i <= 0x3ef; i += 8)
                Set_messaging_buf(i, 0);
            if ((++byte_7E1CDF & 0xf) == 0)
            {
                vwf_curline = 4;
                vwf_flag_next_line = 1;
                return true;
            }
        } while (r2-- != 0);
        return false;
    }

    private static void RenderText_SetDefaultWindowPosition()
    {
        ushort y = (ushort)(link_y_coord - BG2VOFS_copy2);
        int flag = (y < 0x78) ? 1 : 0;
        text_msgbox_topleft = kText_Positions[flag];
    }

    private static void RenderText_DrawBorderInitialize()
    {
        text_msgbox_topleft_copy = text_msgbox_topleft;
    }

    private static int RenderText_DrawBorderRow(int d, int y)
    {
        y >>= 1;
        Set_vram_upload_data(d++, swap16(text_msgbox_topleft_copy));
        text_msgbox_topleft_copy += 0x20;
        Set_vram_upload_data(d++, 0x2F00);
        Set_vram_upload_data(d++, kText_BorderTiles[y]);
        for (int i = 0; i < 22; i++)
            Set_vram_upload_data(d++, kText_BorderTiles[y + 1]);
        Set_vram_upload_data(d++, kText_BorderTiles[y + 2]);
        Set_vram_upload_data(d, 0xffff);
        return d;
    }

    private static void Text_BuildCharacterTilemap()
    {
        for (int i = 0; i < 126; i++)
        {
            BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x1300 + i * 2), text_tilemap_cur++);
        }
        RenderText_Refresh();
    }

    private static void RenderText_Refresh()
    {
        RenderText_DrawBorderInitialize();
        text_msgbox_topleft_copy += 0x21;
        int d = 0;
        int s = 0;
        for (int j = 0; j != 6; j++)
        {
            Set_vram_upload_data(d++, swap16(text_msgbox_topleft_copy));
            text_msgbox_topleft_copy += 0x20;
            Set_vram_upload_data(d++, 0x2900);
            for (int i = 0; i != 21; i++)
                Set_vram_upload_data(d++, BitConverter.ToUInt16(Ram.g_ram, 0x1300 + (s++) * 2));
        }
        Set_vram_upload_data(d, 0xffff);
        nmi_load_bg_from_vram = 1;
    }

    // ========== Death animation helpers ==========

    public static void Death_InitializeGameOverLetters()
    {
        flag_for_boomerang_in_place = 0;
        for (int i = 0; i < 8; i++)
        {
            ancilla_x_lo[i] = 0xb0;
            ancilla_x_hi[i] = 0;
        }
        ancilla_type[0] = 1;
        hookshot_effect_index = 6;
    }

    private static void Death_PlayerSwoon()  // 8ff5e3
    {
        int k = link_var30d;
        if (sign8(--some_animation_timer))
        {
            k++;
            if (k == 15)
                return;
            if (k == 14)
                submodule_index++;
            link_var30d = (byte)k;
            some_animation_timer_steps = kDeath_AnimCtr0[k];
            some_animation_timer = kDeath_AnimCtr1[k];
        }
        if (k != 13 || link_visibility_status == 12)
            return;
        byte y = (byte)(link_y_coord + 16 - BG2VOFS_copy2);
        byte x = (byte)(link_x_coord + 7 - BG2HOFS_copy2);
        Oam.SetOamPlain(Oam.oam_buf + 0x74 * 4, x, y, 0xaa, (byte)(kDeath_SprFlags[link_is_on_lower_level] | 2), 2);
    }

    private static void Death_PrepFaint()
    {
        link_direction_facing = 2;
        player_unk1 = 1;
        link_var30d = 0;
        some_animation_timer_steps = 0;
        some_animation_timer = VersionTables.Byte("kDeathPrepFaint_Delay", 5);
        link_hearts_filler = 0;
        link_health_current = 0;
        Link_ResetProperties_C();
        player_on_somaria_platform = 0;
        draw_water_ripples_or_grass = 0;
        link_is_bunny_mirror = 0;
        bitmask_of_dragstate = 0;
        flag_is_ancilla_to_pick_up = 0;
        link_auxiliary_state = 0;
        link_incapacitated_timer = 0;
        link_give_damage = 0;
        link_is_transforming = 0;
        link_speed_setting = 0;
        link_need_for_poof_for_transform = 0;
        if (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0)) link_is_bunny = 0;
        link_timer_tempbunny = 0;
        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
            LoadActualGearPalettes();
        sound_effect_1 = (byte)(0x27 | Misc.Link_CalculateSfxPan());
        for (int i = 0; i != 4; i++)
            if (Get_link_bottle_info(i) == 6) return;
        Set_index_of_changable_dungeon_objs(0, 0);
        Set_index_of_changable_dungeon_objs(1, 0);
    }

    // ========== CopySaveToWRAM ==========

    public static void CopySaveToWRAM()
    {
        int k = 0xf;
        bird_travel_x_hi[k] = 0;
        bird_travel_y_hi[k] = 0;
        bird_travel_x_lo[k] = 0;
        bird_travel_y_lo[k] = 0;
        Set_birdtravel_var1(k, 0);
        int srcOff = BitConverter.ToUInt16(Ram.g_ram, 0);
        Array.Copy(Env.sram, srcOff, Ram.g_ram, save_dung_info_offset, 0x500);
        bg_tile_animation_countdown = 7;
        word_7EC013 = 7;
        word_7EC00F = 0;
        word_7EC015 = 0;
        word_7E0219 = 0x6040;
        word_7E021D = 0x4841;
        word_7E021F = 0x7f;
        word_7E0221 = 0xffff;
        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
            mosaic_level = 0;
        hud_var1 = 128;
        main_module_index = 5;
        submodule_index = 0;
        which_entrance = 0;
        nmi_disable_core_updates = 0;
        hud_palette = 0;
        if (ParallelWorlds.On)
            link_health_current = link_health_capacity;   // (07:FEA0)
    }

    // ========== Display Select Menu ==========

    public static void DisplaySelectMenu()
    {
        choice_in_multiselect_box_bak = choice_in_multiselect_box;
        dialogue_message_index = 0x186;
        byte bak = main_module_index;
        Main_ShowTextMessage();
        main_module_index = bak;
        subsubmodule_index = 0;
        submodule_index = 11;
        saved_module_for_menu = main_module_index;
        main_module_index = 14;
    }

}
