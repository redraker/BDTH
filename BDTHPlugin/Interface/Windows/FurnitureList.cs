using System;
using System.Numerics;

using Dalamud.Interface.Windowing;

using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace BDTHPlugin.Interface.Windows
{
  public class FurnitureList() : Window("가구 목록##BDTHList")
  {
    private static PluginMemory Memory => Plugin.GetMemory();
    private static Configuration Configuration => Plugin.GetConfiguration();

    private ulong? _lastActiveItem;
    private byte _renderCount;

    public override void PreDraw()
    {
      // Only allows furnishing list when the housing window is open.
      // Disallows the ability to open furnishing list outdoors.
      IsOpen &= Memory.IsHousingOpen() && !Plugin.IsOutdoors();
      if (IsOpen && Configuration.BackgroundTransparency > 0)
        ImGui.SetNextWindowBgAlpha(Configuration.BackgroundOpacity);
    }

    private static void DrawDistance(float distance)
    {
      ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(.5f, .5f, .5f, 1));

      var distanceString = distance.ToString("F2");

      var strWidth = ImGui.CalcTextSize(distanceString).X;
      var containerWidth = ImGui.GetContentRegionAvail().X;

      var padding = ImGui.GetStyle().ItemSpacing.X;
      var x = ImGui.GetCursorPosX() + containerWidth - strWidth - padding;

      ImGui.SetCursorPosX(x);
      ImGui.Text(distanceString);
      ImGui.PopStyleColor();
    }

    private static (string, ushort) GetHousingItem(GameObject gameObject)
    {
      var name = "";
      ushort icon = 0;

      if (Plugin.TryGetYardObject(gameObject.BaseId, out var yardObject))
      {
        name = yardObject.Item.Value.Name.ToString();
        icon = yardObject.Item.Value.Icon;
      }
      else if (Plugin.TryGetFurnishing(gameObject.BaseId, out var furnitureObject))
      {
        name = furnitureObject.Item.Value.Name.ToString();
        icon = furnitureObject.Item.Value.Icon;
      }

      return (name, icon);
    }

    public override unsafe void Draw()
    {
      var fontScale = ImGui.GetIO().FontGlobalScale;

      SizeConstraints = new WindowSizeConstraints
      {
        MinimumSize = new Vector2(275 * fontScale, 100 * fontScale),
        MaximumSize = new Vector2(400 * fontScale, 1000 * fontScale)
      };

      DrawContents();
    }

    private string _search = "";

    internal unsafe void DrawContents()
    {
      if (!Memory.IsHousingOpen() || Plugin.IsOutdoors())
        return;
      var fontScale = ImGui.GetIO().FontGlobalScale;
      var hasActiveItem = Memory.HousingStructure->ActiveItem != null;
      ImGui.SetNextItemWidth(-1);
      ImGui.InputTextWithHint("##search", "가구 이름 검색", ref _search, 128);
      var sortByDistance = Configuration.SortByDistance;
      if (ImGui.Checkbox("거리순 정렬", ref sortByDistance))
      {
        Configuration.SortByDistance = sortByDistance;
        Configuration.Save();
      }

      ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(0, 8));
      ImGui.Separator();
      ImGui.PopStyleVar();

      // Inherit the existing background without another opaque layer.
      ImGui.SetNextWindowBgAlpha(0f);
      ImGui.BeginChild("FurnishingList");
      try
      {
        var player = Plugin.ObjectTable.LocalPlayer;
        if (player == null || !ImGui.BeginTable("FurnishingListItems", 3, ImGuiTableFlags.RowBg))
          return;
        try
        {
          ImGui.TableSetupColumn("아이콘", ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 3.5f);
          ImGui.TableSetupColumn("가구 이름", ImGuiTableColumnFlags.WidthStretch, 0f);
          ImGui.TableSetupColumn("거리", ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 4);
          ImGui.TableHeadersRow();
          DrawRows(player.Position, sortByDistance, hasActiveItem, fontScale);
        }
        finally { ImGui.EndTable(); }
      }
      finally { ImGui.EndChild(); }
    }

    private unsafe void DrawRows(Vector3 playerPos, bool sortByDistance, bool hasActiveItem, float fontScale)
    {

      try
      {
        if (!Memory.GetFurnishings(out var items, playerPos, sortByDistance))
          return;

        for (var i = 0; i < items.Count; i++)
        {
          var item = items[i];
          var (name, icon) = GetHousingItem(item);
          if (name.Length == 0 || icon == 0 || !name.Contains(_search, StringComparison.OrdinalIgnoreCase))
            continue;

          ImGui.TableNextRow(ImGuiTableRowFlags.None, 28 * fontScale);
          ImGui.TableNextColumn();
          ImGui.AlignTextToFramePadding();

          // The currently selected item.
          var thisActive = hasActiveItem && item.SharedGroupLayoutInstance == Memory.HousingStructure->ActiveItem;

          if (ImGui.Selectable($"##Item{i}", thisActive, ImGuiSelectableFlags.SpanAllColumns, new(0, 20 * fontScale)))
            Memory.SelectItem((IntPtr)Memory.HousingStructure, (IntPtr)item.SharedGroupLayoutInstance);

          if (thisActive)
            ImGui.SetItemDefaultFocus();

          // Scroll if the active item has changed from last time.
          if (thisActive && _lastActiveItem != (ulong)Memory.HousingStructure->ActiveItem)
            ImGui.SetScrollHereY();

          var distance = Util.DistanceFromPlayer(item, playerPos);

          ImGui.SameLine();
          Plugin.DrawIcon(icon, new Vector2(24 * fontScale, 24 * fontScale));

          ImGui.TableNextColumn();
          ImGui.Text(name);

          ImGui.TableNextColumn();
          DrawDistance(distance);
        }

        if (_renderCount >= 10)
          _lastActiveItem = (ulong)Memory.HousingStructure->ActiveItem;
        if (_renderCount != 10)
          _renderCount++;
      }
      catch (Exception ex)
      {
        Plugin.Log.Error(ex, ex.Source ?? "No source found");
      }
    }
  }
}
