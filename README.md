# Stickman Awakening (Stickman RPG)

Game hành động RPG 3D phong cách stickman combat, xây dựng trên **Unity `6000.3.30f1` (Unity 6.3 LTS URP)**.

## Tính năng chính
- **Combat & Camera góc nhìn thứ ba:** Combo 3 đòn (`LMB`), đòn nặng (`RMB`), né i-frame (`Space`/`Shift`), đỡ & Perfect Parry phản đòn (`F`), khóa mục tiêu (`Tab`), 4 ô kỹ năng (`1–4`) và biến thể Touch/Mobile HUD (`F9`).
- **Hệ thống RPG & Nghề phụ:** 5 chỉ số vĩnh viễn (`Sức mạnh`, `Trí lực`, `Nhanh nhẹn`, `Thể lực`, `May mắn`), 10 hệ nguyên tố khắc chế & cộng hưởng, 9 ô trang bị chính + so sánh chỉ số + live 3D preview (`[I]`), sách kỹ năng nâng cấp mỗi 10 cấp (`[K]`), nghề phụ Rèn đúc/Chế dược/Thám hiểm (`[B]`) và bảng rơi đồ cố định `n` món.
- **Thế giới & UI (TASK 0–6):** 3 scene (`Bootstrap`, `NewbieHub`, `Field_01`), hệ thống NPC sảnh kèm biển hiệu 3D & hộp thoại (`[E]`), Minimap trực tiếp & Bản đồ khu vực (`[M]`).
- **Đồ họa & Shader URP tùy chỉnh:**
  - `Custom/StickmanToonOutline`: Cel-shading 2 lớp + Fresnel rim + viền mực đen inverted-hull.
  - `Custom/StickmanVfxAdditive`: Hiệu ứng kỹ năng cộng sáng cuộn/xoay UV.
  - `Custom/StickmanWaterDome`: Vòm nước Fresnel + caustic.
  - Thư viện tích hợp: **UIEffect (`com.coffee.ui-effect`)** và **DOTween**.

## Cách mở & chạy trong Unity
1. Mở project bằng **Unity `6000.3.30f1`** (Unity Hub → Add project from disk).
2. Mở scene `Assets/_Game/Scenes/Bootstrap.unity` rồi bấm **Play**.
3. Để tái tạo toàn bộ asset, dữ liệu `ScriptableObject`, icon và 3 scene từ mã nguồn: chọn menu **`Tools → StickmanRPG → Build Vertical Slice`**.

## Kiểm thử (EditMode Tests)
- Chạy **Window → General → Test Runner → EditMode** trong Unity Editor (17/17 tests pass gồm `CharacterStatsTests`, `DamageCalculatorTests`, `InventoryAndSkillTests`, `LootRollerTests`, `DesignSystemTests` và `DesignPackIntegrationTests`).
