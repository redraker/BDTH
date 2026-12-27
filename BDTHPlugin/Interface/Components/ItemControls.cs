using System.Numerics;

using Dalamud.Interface;
using Dalamud.Interface.Components;

using Dalamud.Bindings.ImGui;

namespace BDTHPlugin.Interface.Components
{
  public class ItemControls
  {
    private static PluginMemory Memory => Plugin.GetMemory();
    private static Configuration Configuration => Plugin.GetConfiguration();

    private static float Drag => Configuration.Drag;

    private float? lockX;
    private float? lockY;
    private float? lockZ;

    private Vector3? copyPosition;
    private float? copyRotation;

    private Vector4 RED = new(1, .2f, .2f, 1);
    private Vector4 GREEN = new(.2f, 1, .2f, 1);
    private Vector4 BLUE = new(.2f, .2f, 1, 1);

    public unsafe void Draw()
    {
      if (Memory.HousingStructure->ActiveItem != null)
      {
        Memory.Position = Memory.ReadPosition();
        // Handle lock logic.
        if (lockX != null)
          Memory.Position.X = (float)lockX;
        if (lockY != null)
          Memory.Position.Y = (float)lockY;
        if (lockZ != null)
          Memory.Position.Z = (float)lockZ;
        Memory.WritePosition(Memory.Position);
      }

      ImGui.BeginGroup();
      {
        ImGui.PushItemWidth(4.5f * ImGui.GetFontSize());
        {
          DrawDragCoord("##bdth-xdrag", ref Memory.Position.X);
          DrawDragCoord("##bdth-ydrag", ref Memory.Position.Y);
          DrawDragCoord("##bdth-zdrag", ref Memory.Position.Z);
          ImGui.Text("위치");

          DrawDragRotate("##bdth-rydrag", ref Memory.Rotation.Y);
          ImGui.Text("회전");
        }
        ImGui.PopItemWidth();
      }
      ImGui.EndGroup();

      if (ImGui.IsItemHovered())
      {
        ImGui.BeginTooltip();
        ImGui.Text("숫자를 좌우로 드래그해 위치와 각도를 조절하세요.");
        ImGui.Text("아래에서 조절 간격을 변경할 수 있습니다.");
        ImGui.EndTooltip();
      }

      ImGui.SameLine();
      ImGui.BeginGroup();
      {
        if (ImGuiComponents.IconButton(FontAwesomeIcon.Copy))
        {
          copyPosition = Memory.Position;
          copyRotation = Memory.Rotation.Y;
        }
        if (ImGui.IsItemHovered())
          ImGui.SetTooltip("위치와 각도 복사");

        ImGui.BeginDisabled(copyPosition == null || copyRotation == null);
        {
          if (ImGuiComponents.IconButton(FontAwesomeIcon.Paste) && copyPosition != null && copyRotation != null)
          {
            Memory.WritePosition(copyPosition.Value);
            Memory.WriteRotation(Memory.Rotation with { Y = copyRotation.Value });
          }
          if (ImGui.IsItemHovered())
            ImGui.SetTooltip("위치와 각도 붙여넣기");
        }
        ImGui.EndDisabled();
      }

      ImGui.EndGroup();

      DrawInputCoord("x 좌표##bdth-x", ref Memory.Position.X, ref lockX, RED);
      DrawInputCoord("y 좌표##bdth-y", ref Memory.Position.Y, ref lockY, GREEN);
      DrawInputCoord("z 좌표##bdth-z", ref Memory.Position.Z, ref lockZ, BLUE);
      DrawInputRotate("Y축 각도(°)##bdth-ry", ref Memory.Rotation.Y);
    }

    private void HandleScrollInput(ref float f)
    {
      if (ImGui.IsMouseHoveringRect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax()))
      {
        var delta = ImGui.GetIO().MouseWheel * Drag;
        if (delta != 0)
        {
          f += delta;
          Memory.WritePosition(Memory.Position);
        }
      }
    }

    private bool DrawDrag(string name, ref float f)
    {
      var changed = ImGui.DragFloat(name, ref f, Drag);
      ImGui.SameLine(0, 4);
      HandleScrollInput(ref f);
      return changed;
    }

    private void DrawDragCoord(string name, ref float f)
    {
      if (DrawDrag(name, ref f))
        Memory.WritePosition(Memory.Position);
    }

    private void DrawDragRotate(string name, ref float f)
    {
      if (DrawDrag(name, ref f))
        Memory.WriteRotation(Memory.Rotation);
    }

    private bool DrawInput(string name, ref float f)
    {
      var changed = ImGui.InputFloat(name, ref f, Drag);
      HandleScrollInput(ref f);
      ImGui.SameLine();
      return changed;
    }

    private void DrawInputCoord(string name, ref float f)
    {
      if (DrawInput(name, ref f))
        Memory.WritePosition(Memory.Position);
    }

    private void DrawInputRotate(string name, ref float f)
    {
      if (DrawInput(name, ref f))
        Memory.WriteRotation(Memory.Rotation);
    }

    static void DrawCircle(Vector4 color)
    {
      ImGui.SameLine();
      var pos = ImGui.GetCursorScreenPos();
      var center = pos.Y + ImGui.GetTextLineHeight() / 2f + 3f;
      ImGui.GetWindowDrawList().AddCircleFilled(new Vector2(pos.X + 12, center), 8, ImGui.GetColorU32(color));
      ImGui.Dummy(new Vector2(24, 24));
    }

    private void DrawInputCoord(string name, ref float f, ref float? locked, Vector4 color)
    {
      DrawInputCoord(name, ref f);
      if (ImGuiComponents.IconButton((int)ImGui.GetID(name), locked == null ? FontAwesomeIcon.Unlock : FontAwesomeIcon.Lock))
        locked = locked == null ? f : null;
      if (ImGui.IsItemHovered())
        ImGui.SetTooltip(locked == null ? "좌표 고정" : "고정 해제");
      DrawCircle(color);
    }
  }
}
