using Dalamud.Interface.Windowing;

using Dalamud.Bindings.ImGui;

namespace BDTHPlugin.Interface.Windows
{
  public class DebugWindow : Window
  {
    private static PluginMemory Memory => Plugin.GetMemory();

    public DebugWindow() : base("BDTH 진단")
    {

    }

    public unsafe override void Draw()
    {
      ImGui.Text($"게임패드 모드: {PluginMemory.GamepadMode}");
      ImGui.Text($"가구 편집 가능: {Memory.CanEditItem()}");
      ImGui.Text($"하우징 메뉴 열림: {Memory.IsHousingOpen()}");
      ImGui.Separator();
      ImGui.Text($"배치 월드: {(ulong)Memory.Layout:X}");
      ImGui.Text($"하우징 구조체: {(ulong)Memory.HousingStructure:X}");
      ImGui.Text($"모드: {Memory.HousingStructure->Mode}");
      ImGui.Text($"상태: {Memory.HousingStructure->State}");
      ImGui.Text($"상태 2: {Memory.HousingStructure->State2}");
      ImGui.Text($"선택한 가구: {(ulong)Memory.HousingStructure->ActiveItem:X}");
      ImGui.Text($"커서 아래 가구: {(ulong)Memory.HousingStructure->HoverItem:X}");
      ImGui.Text($"회전 중: {Memory.HousingStructure->Rotating}");
      ImGui.Separator();
      ImGui.Text($"하우징 모듈: {(ulong)Memory.HousingModule:X}");
      ImGui.Text($"현재 구역: {(ulong)Memory.HousingModule->CurrentTerritory:X}");
      ImGui.Text($"실외 구역: {(ulong)Memory.HousingModule->OutdoorTerritory:X}");
      ImGui.Text($"실내 구역: {(ulong)Memory.HousingModule->IndoorTerritory:X}");
      var active = Memory.HousingStructure->ActiveItem;
      if (active != null)
      {
        ImGui.Separator();
        var pos = Memory.HousingStructure->ActiveItem->Transform.Translation;
        ImGui.Text($"위치: {pos.X}, {pos.Y}, {pos.Z}");
      }
    }
  }
}
