using System;
using System.Numerics;

using Dalamud.Interface.Components;
using Dalamud.Interface.Windowing;

using Dalamud.Bindings.ImGui;
using Dalamud.Bindings.ImGuizmo;

using BDTHPlugin.Interface.Components;

namespace BDTHPlugin.Interface.Windows
{
  public class MainWindow(Gizmo gizmo) : Window("BDTH  |  하우징 도구##BDTH",
    ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
  {
    private static PluginMemory Memory => Plugin.GetMemory();
    private static Configuration Configuration => Plugin.GetConfiguration();

    private static readonly Vector4 RedColor = new(1, .77f, .47f, 1);

    private readonly ItemControls _itemControls = new();

    public bool Reset;

    // The window and its two side-by-side panels overlap in two layers.
    // Their combined transmittance is the product of the layer transmittances.
    private static float LayerOpacity => 1f - MathF.Sqrt(1f - Configuration.BackgroundOpacity);

    public override void PreDraw()
    {
      var unit = ImGui.GetFontSize();
      SizeConstraints = new WindowSizeConstraints
      {
        MinimumSize = new Vector2(39, 24) * unit,
        MaximumSize = new Vector2(float.MaxValue)
      };
      ImGui.SetNextWindowSize(new Vector2(45, 28) * unit, ImGuiCond.FirstUseEver);
      if (Configuration.BackgroundTransparency > 0)
        ImGui.SetNextWindowBgAlpha(LayerOpacity);
      if (!Reset)
        return;
      Reset = false;
      ImGui.SetNextWindowPos(new Vector2(69, 69), ImGuiCond.Always);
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
      var panelAlpha = Configuration.BackgroundTransparency > 0 ? LayerOpacity : .98f;
      ImGui.PushStyleColor(ImGuiCol.ChildBg, new Vector4(.065f, .09f, .07f, panelAlpha));
      ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(.14f, .18f, .15f, 1));
      ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(.19f, .32f, .20f, 1));
      ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(.26f, .45f, .28f, 1));
      ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(.22f, .39f, .24f, 1));
      ImGui.PushStyleColor(ImGuiCol.Header, new Vector4(.20f, .35f, .21f, 1));
      ImGui.PushStyleColor(ImGuiCol.CheckMark, accent);
      ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, unit * .55f);
      ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, unit * .6f);
      try
      {
        ImGui.BeginChild("##navigation", new Vector2(9 * unit, 0));
        try
        {
          ImGui.Spacing();
          ImGui.TextColored(accent, "  BDTH");
          ImGui.TextDisabled($"  v{typeof(Plugin).Assembly.GetName().Version}");
          ImGui.Spacing();
          for (var i = 0; i < Titles.Length; i++)
          {
            if (i != 1)
            {
              ImGui.Separator();
              ImGui.TextDisabled(i == 0 ? "  하우징" : "  환경 설정");
            }
            ImGui.PushStyleColor(ImGuiCol.Button, i == _page
              ? new Vector4(.19f, .32f, .20f, 1) : Vector4.Zero);
            if (ImGui.Button(Titles[i], new Vector2(-1, 2.2f * unit)))
              _page = i;
            ImGui.PopStyleColor();
          }
        }
        finally { ImGui.EndChild(); }
        ImGui.SameLine();
        ImGui.BeginChild("##page" + _page);
        try
        {
          ImGui.Indent(unit * .6f);
          ImGui.Spacing();
          ImGui.TextColored(accent, Titles[_page]);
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
          ImGui.Unindent(unit * .6f);
        }
        finally { ImGui.EndChild(); }
      }
      finally
      {
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(7);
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
        _itemControls.Draw();

      ImGui.Separator();
      DrawStep();
    }

    private static void DrawStep()
    {
      // Drag amount for the inputs.
      var drag = Configuration.Drag;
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
