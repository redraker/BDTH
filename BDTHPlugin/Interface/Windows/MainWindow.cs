using System;
using System.Numerics;

using Dalamud.Interface.Components;
using Dalamud.Interface.Windowing;

using Dalamud.Bindings.ImGui;
using Dalamud.Bindings.ImGuizmo;

using BDTHPlugin.Interface.Components;

namespace BDTHPlugin.Interface.Windows
{
  public class MainWindow(Gizmo gizmo) : Window($"BDTH  |  하우징 도구   v{typeof(Plugin).Assembly.GetName().Version}###BDTH-Slim",
    ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
  {
    private static PluginMemory Memory => Plugin.GetMemory();
    private static Configuration Configuration => Plugin.GetConfiguration();

    private static readonly Vector4 RedColor = new(1, .77f, .47f, 1);

    private readonly ItemControls _itemControls = new();

    public bool Reset;

    public override void PreDraw()
    {
      var unit = ImGui.GetFontSize();
      SizeConstraints = new WindowSizeConstraints
      {
        MinimumSize = new Vector2(29, 18) * unit,
        MaximumSize = new Vector2(float.MaxValue)
      };
      ImGui.SetNextWindowSize(new Vector2(34, 27) * unit, ImGuiCond.FirstUseEver);
      if (Reset)
      {
        Reset = false;
        ImGui.SetNextWindowPos(new Vector2(69, 69), ImGuiCond.Always);
      }

      // Only the outer window paints the background, so opacity applies once.
      ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(.065f, .09f, .07f, Configuration.BackgroundOpacity));
      ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(.21f, .29f, .23f, 1));
      ImGui.PushStyleColor(ImGuiCol.TitleBg, new Vector4(.10f, .14f, .11f, 1));
      ImGui.PushStyleColor(ImGuiCol.TitleBgActive, new Vector4(.13f, .18f, .15f, 1));
      ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(.34f, .26f) * unit);
      ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
      ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, unit * .4f);
      ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(.45f, .22f) * unit);
      ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(.38f, .3f) * unit);
    }

    public override void PostDraw()
    {
      ImGui.PopStyleVar(5);
      ImGui.PopStyleColor(4);
    }

    private readonly FurnitureList _list = new();
    private int _page;
    private static readonly string[] Titles = ["가구 배치", "가구 목록", "화면 설정"];
    private static readonly string[] Hints =
    [
      "회전 모드에서 가구를 선택한 뒤 위치와 각도를 조절하세요.",
      "실내 가구를 검색하고 원하는 항목을 눌러 선택하세요.",
      "배경 투명도와 하우징 메뉴에 함께 표시할 창을 설정하세요."
    ];

    public override unsafe void Draw()
    {
      var unit = ImGui.GetFontSize();
      var accent = new Vector4(.56f, .91f, .58f, 1);
      ImGui.PushStyleColor(ImGuiCol.ChildBg, Vector4.Zero);
      ImGui.PushStyleColor(ImGuiCol.Separator, new Vector4(.18f, .23f, .19f, 1));
      ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(.14f, .18f, .15f, 1));
      ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(.19f, .32f, .20f, 1));
      ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(.26f, .45f, .28f, 1));
      ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(.22f, .39f, .24f, 1));
      ImGui.PushStyleColor(ImGuiCol.Header, new Vector4(.20f, .35f, .21f, 1));
      ImGui.PushStyleColor(ImGuiCol.CheckMark, accent);
      ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, unit * .34f);
      try
      {
        DrawTabs(unit, accent);
        var visible = ImGui.BeginChild("##page" + _page);
        try
        {
          if (!visible)
            return;
          ImGui.TextWrapped(Hints[_page]);
          ImGui.Separator();
          if (_page == 0)
          {
            DrawToolbar();
            DrawEditor();
          }
          else if (_page == 1)
          {
            if (!Memory.IsHousingOpen() || Plugin.IsOutdoors())
              DrawError("실내에서 하우징 메뉴를 열어 주세요.");
            else
              _list.DrawContents();
          }
          else
            DrawSettings();
        }
        finally { ImGui.EndChild(); }
      }
      finally
      {
        ImGui.PopStyleVar();
        ImGui.PopStyleColor(8);
      }
    }

    private void DrawTabs(float unit, Vector4 accent)
    {
      // Equal widths keep the three tabs aligned as the window is resized.
      var gap = unit * .14f;
      var width = MathF.Floor((ImGui.GetContentRegionAvail().X - gap * (Titles.Length - 1)) / Titles.Length);
      for (var i = 0; i < Titles.Length; ++i)
      {
        if (i > 0)
          ImGui.SameLine(0, gap);
        var selected = i == _page;
        ImGui.PushStyleColor(ImGuiCol.Button, selected ? new Vector4(.15f, .25f, .18f, 1) : Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.Text, selected ? accent : new Vector4(.73f, .81f, .74f, 1));
        if (ImGui.Button(Titles[i], new Vector2(width, 2f * unit)))
          _page = i;
        ImGui.PopStyleColor(2);

        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var color = selected ? accent : new Vector4(.24f, .32f, .26f, 1);
        ImGui.GetWindowDrawList().AddLine(new Vector2(min.X, max.Y - 1), new Vector2(max.X, max.Y - 1),
          ImGui.GetColorU32(color), selected ? 2f : 1f);
      }
    }

    private void DrawToolbar()
    {
      var placeAnywhere = Configuration.PlaceAnywhere;
      if (ImGui.Checkbox("자유 배치", ref placeAnywhere))
      {
        // Set the place anywhere based on the checkbox state.
        PluginMemory.SetPlaceAnywhere(placeAnywhere);
        Configuration.PlaceAnywhere = placeAnywhere;
        Configuration.Save();
      }
      DrawTooltip("게임의 기본 배치 제한을 해제합니다.");

      ImGui.SameLine();

      // Checkbox is clicked, set the configuration and save.
      var useGizmo = Configuration.UseGizmo;
      if (ImGui.Checkbox("이동 도구", ref useGizmo))
      {
        Configuration.UseGizmo = useGizmo;
        Configuration.Save();
      }
      DrawTooltip("선택한 가구에 축별 이동 도구를 표시합니다.");

      ImGui.SameLine();

      // Checkbox is clicked, set the configuration and save.
      var doSnap = Configuration.DoSnap;
      if (ImGui.Checkbox("간격 맞춤", ref doSnap))
      {
        Configuration.DoSnap = doSnap;
        Configuration.Save();
      }
      DrawTooltip("아래에 설정한 간격만큼 이동합니다.");

      ImGui.SameLine();
      if (ImGuiComponents.IconButton(1, gizmo.Mode == ImGuizmoMode.Local ? Dalamud.Interface.FontAwesomeIcon.ArrowsAlt : Dalamud.Interface.FontAwesomeIcon.Globe))
        gizmo.Mode = gizmo.Mode == ImGuizmoMode.Local ? ImGuizmoMode.World : ImGuizmoMode.Local;

      DrawTooltip(
      [
        $"좌표 기준: {(gizmo.Mode == ImGuizmoMode.Local ? "가구" : "월드")}",
        "이동 축을 가구 방향 또는 월드 방향에 맞춥니다."
      ]);

      ImGui.Separator();
    }

    private unsafe void DrawEditor()
    {
      if (!Memory.IsHousingOpen())
        DrawError("먼저 하우징 메뉴를 열어 주세요.");
      else if (PluginMemory.GamepadMode)
        DrawError("게임패드 모드는 지원하지 않습니다.");
      else if (Memory.HousingStructure->ActiveItem == null || Memory.HousingStructure->Mode != HousingLayoutMode.Rotate)
      {
        DrawError("회전 모드에서 가구를 선택해 주세요.");
        ImGuiComponents.HelpMarker("선택해도 인식되지 않으면 /bdth debug 결과를 디스코드에 제보해 주세요.");
      }
      else
      {
        ImGui.PushItemWidth(ImGui.GetContentRegionAvail().X * .47f);
        try { _itemControls.Draw(); }
        finally { ImGui.PopItemWidth(); }
      }

      ImGui.Separator();
      DrawStep();
    }

    private static void DrawStep()
    {
      // Drag amount for the inputs.
      var drag = Configuration.Drag;
      ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X * .47f);
      if (ImGui.InputFloat("조절 간격", ref drag, 0.05f))
      {
        drag = Math.Min(Math.Max(0.001f, drag), 10f);
        Configuration.Drag = drag;
        Configuration.Save();
      }
      DrawTooltip("드래그와 이동 도구의 간격 맞춤에 사용할 값을 지정합니다.");

    }

    private static unsafe void DrawSettings()
    {
      var transparency = Configuration.BackgroundTransparency;
      ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X * .55f);
      if (ImGui.SliderInt("UI 배경 투명도", ref transparency, 0, 100, "%d%%"))
        Configuration.BackgroundTransparency = Math.Clamp(transparency, 0, 100);
      // Releasing the slider can happen one frame after its last value change.
      if (ImGui.IsItemDeactivatedAfterEdit())
        Configuration.Save();
      DrawTooltip("0%는 기본 배경, 100%는 완전 투명입니다. 글자와 버튼은 그대로 보입니다.");
      ImGui.Separator();

      var dummyHousingGoods = AtkManager.HousingGoods != null && AtkManager.HousingGoods.IsVisible;
      var dummyInventory = AtkManager.InventoryVisible;

      if (ImGui.Checkbox("게임 내 가구 목록 표시", ref dummyHousingGoods))
      {
        AtkManager.ShowFurnishingList(dummyHousingGoods);

        Configuration.DisplayFurnishingList = dummyHousingGoods;
        Configuration.Save();
      }

      if (ImGui.Checkbox("소지품 표시", ref dummyInventory))
      {
        AtkManager.ShowInventory(dummyInventory);

        Configuration.DisplayInventory = dummyInventory;
        Configuration.Save();
      }

      if (ImGui.Button("가구 목록을 별도 창으로 열기"))
        Plugin.CommandManager.ProcessCommand("/bdth list");
      DrawTooltip(
      [
        "거리순으로 정렬하고 가구를 선택할 수 있습니다.",
        "실내에서만 사용할 수 있습니다."
      ]);

      var autoVisible = Configuration.AutoVisible;
      if (ImGui.Checkbox("하우징 메뉴를 열 때 BDTH 자동 표시", ref autoVisible))
      {
        Configuration.AutoVisible = autoVisible;
        Configuration.Save();
      }


    }

    private static void DrawTooltip(string[] text)
    {
      if (ImGui.IsItemHovered())
      {
        ImGui.BeginTooltip();
        foreach (var t in text)
          ImGui.Text(t);
        ImGui.EndTooltip();
      }
    }

    private static void DrawTooltip(string text)
    {
      DrawTooltip([text]);
    }

    private static void DrawError(string text)
    {
      ImGui.PushStyleColor(ImGuiCol.Text, RedColor);
      ImGui.Text(text);
      ImGui.PopStyleColor();
    }
  }
}
