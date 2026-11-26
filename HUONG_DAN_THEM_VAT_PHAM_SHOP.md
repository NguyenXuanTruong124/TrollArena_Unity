# HƯỚNG DẪN THÊM VẬT PHẨM MỚI VÀO SHOP & INVENTORY (TROLL ARENA)

Tài liệu này hướng dẫn chi tiết từng bước để thêm một vật phẩm mới (Trang phục/Skin, Phụ kiện/Accessory, hoặc Động tác/Emote) vào hệ thống Cửa hàng (Shop) và Túi đồ (Inventory).

---

## I. NGUYÊN LÝ HOẠT ĐỘNG CỦA HỆ THỐNG

Hệ thống hoạt động theo mô hình Client - Server:

1. **Backend (Database PostgreSQL & NestJS API):**
   - Là **nguồn chân lý (Single Source of Truth)** quản lý:
     - Giá bán (`price`).
     - Loại tiền thanh toán (`currency_type`: `coins` hoặc `gems`).
     - Trạng thái đang bán (`is_active: true`).
     - Quyền sở hữu của từng người chơi (`user_inventory`).
     - Trừ tiền an toàn khi mua (`POST /api/shop/purchase`).
2. **Client (Unity Frontend):**
   - Chịu trách nhiệm hiển thị 3D Preview (Model, Texture, Material) và 2D UI (Icon, Card, Tên hiển thị).
   - Tự động gọi API `GET /api/items` mỗi khi mở Shop để đồng bộ giá và loại tiền thực tế từ Server.
   - Khi người chơi mua thành công, vật phẩm sẽ tự động xuất hiện bên **Kho đồ (Inventory)** để bấm **EQUIP**.

---

## II. QUY TRÌNH THÊM TRANG PHỤC (SKIN) NHÂN VẬT MỚI

> **Ví dụ cụ thể:** Thêm một Skin mới tên là **Reiny Vàng (Golden Reiny)** với mã định danh `reiny_golden`, giá **3,000 Coins**.

---

### BƯỚC 1: Khai báo vật phẩm ở Backend (Cơ sở dữ liệu)

Mỗi vật phẩm muốn bán trên Shop bắt buộc phải tồn tại trong bảng `items` của Database.

#### Cách 1: Sử dụng Prisma Studio (Giao diện Web trực quan - Khuyên dùng)
1. Mở Terminal trong thư mục backend `TrollArena_BE`:
   ```bash
   cd d:\Fall2026\DATN\TrollArena_BE
   npx prisma studio
   ```
2. Mở trình duyệt tại địa chỉ `http://localhost:5555`.
3. Chọn bảng **`items`** -> Nhấn nút **Add record**:
   - `id`: Nhấn sinh UUID tự động (hoặc để mặc định).
   - `name`: `reiny_golden` *(⚠️ QUAN TRỌNG: Đây là ID duy nhất dùng để đối soát giữa Unity và Server)*.
   - `category_id`: Chọn ID danh mục Skin (ví dụ: `d4fa2fb5-0592-4e40-bbff-b100286c6153`).
   - `item_type`: `skin`
   - `price`: `3000`
   - `currency_type`: `coins` *(hoặc `gems` nếu muốn bán bằng kim cương)*.
   - `is_active`: `true`
4. Nhấn **Save 1 change**.

#### Cách 2: Chạy câu lệnh SQL trực tiếp (pgAdmin / DBeaver / psql)
```sql
INSERT INTO items (id, category_id, name, item_type, price, currency_type, is_active, created_at)
VALUES (
    gen_random_uuid(),
    'd4fa2fb5-0592-4e40-bbff-b100286c6153', -- ID danh mục Skin
    'reiny_golden',                          -- Tên mã định danh
    'skin',
    3000,                                    -- Giá bán
    'coins',                                 -- 'coins' hoặc 'gems'
    true,
    NOW()
);
```

---

### BƯỚC 2: Cấu hình Tài nguyên & Catalog trong Unity

#### 2.1. Chuẩn bị Texture / Material
1. Import Texture của Skin vào thư mục dự án (ví dụ: `Assets/_TrollArena/Assets/06_Inventory-Shop/Textures/`).
2. Tạo Material mới (hoặc nhân bản từ Material cũ của Reiny):
   - Chuột phải trong Project -> **Create > Material** -> Đặt tên `M_Reiny_Golden`.
   - Gán Texture vừa tạo vào Shader của Material.

#### 2.2. Tạo file Skin Definition (`ReinySkinDefinition`)
1. Trong cửa sổ Project, điều hướng tới thư mục lưu skin:
   - Đường dẫn khuyên dùng: `Assets/_TrollArena/Data/Skins/` (hoặc thư mục chứa các file skin hiện tại).
2. Nhấp chuột phải -> **Create > Cosmetics > Reiny > Skin Definition**.
3. Đặt tên file là `Skin_Reiny_Golden.asset`.
4. Trong cửa sổ **Inspector**, thiết lập các trường:
   - **Skin Id**: `reiny_golden` *(⚠️ BẮT BUỘC phải trùng khớp 100% với cột `name` trên Database)*.
   - **Display Name**: `Golden Reiny` *(Tên hiển thị lên giao diện)*.
   - **Material**: Kéo file `M_Reiny_Golden` vào ô này.
   - **Thumbnail**: Kéo ảnh Icon (Sprite 2D) của skin vào ô này để hiển thị trên ô thẻ bài.

#### 2.3. Đăng ký Skin vào `ReinySkinCatalog`
1. Tìm file Catalog lưu trong Resources:
   - Vị trí: `Assets/_TrollArena/Resources/ReinySkinCatalog.asset`
2. Chọn file `ReinySkinCatalog` -> nhìn vào cửa sổ **Inspector**.
3. Tại danh sách **Skins**:
   - Tăng `Size` lên thêm 1 (hoặc kéo thả trực tiếp file `Skin_Reiny_Golden` vào cuối danh sách).
4. Nhấn `Ctrl + S` để lưu thay đổi.

---

### BƯỚC 3: Kiểm tra trong Game (Testing)

1. Đảm bảo Backend Server đang chạy (`http://localhost:3000`).
2. Mở Scene `Assets/_TrollArena/Scenes/Bootstrap/Bootstrap.unity` hoặc `RoomMenu.unity`.
3. Bấm **Play** và Đăng nhập:
   - **Vào Shop:**
     - Bạn sẽ thấy ô thẻ bài **Golden Reiny** xuất hiện với icon Coin màu vàng kèm giá `3,000`.
     - Nhấp chọn ô: Model 3D bên phải sẽ lập tức đổi sang Material vàng. Nút bấm hiển thị `3,000 COINS`.
     - Nếu bấm Mua: Trừ tiền thành công, nút chuyển sang màu xám và hiện `OWNED`.
   - **Vào Kho đồ (Inventory):**
     - Mở Balo/Túi đồ: **Golden Reiny** đã tự động có mặt trong kho đồ.
     - Chọn ô và bấm nút đỏ **EQUIP**: Nhân vật trang bị skin mới, nút chuyển sang xám **EQUIPPED**.

---

## III. QUY TRÌNH THÊM PHỤ KIỆN (ACCESSORY) HOẶC EMOTE

Nếu trong tương lai bạn mở rộng bán Phụ kiện (Mũ, Cánh, Vũ khí...) hoặc Động tác (Emote):

### 1. Ở Backend:
- Thêm record vào bảng `items` với:
  - `item_type`: `'accessory'` hoặc `'emote'` hoặc `'weapon'`.
  - `category_id`: ID của danh mục tương ứng.

### 2. Ở Unity:
1. Tạo ScriptableObject dữ liệu vật phẩm:
   - Chuột phải -> **Create > Troll Arena > Shop > Shop Item Data**.
   - Đặt tên file (ví dụ: `Item_SantaHat.asset`).
2. Trong Inspector:
   - `Item Id`: Khớp với `name` trong DB (ví dụ: `hat_santa`).
   - `Display Name`: `Santa Hat`.
   - `Category`: Chọn `Accessory` hoặc `Emote`.
   - `Thumbnail`: Sprite icon.
   - `Preview Prefab`: Prefab 3D của phụ kiện (để gắn lên preview).
3. Thêm vào `ShopCatalog.asset`:
   - Mở file `ShopCatalog` được gán trong `ShopUIController` (ô `Catalog`), thêm `Item_SantaHat` vào danh mục.

---

## IV. BẢNG TỔNG HỢP CÁC LƯU Ý QUAN TRỌNG

| Thành phần | Quy tắc bắt buộc | Hậu quả nếu làm sai |
| :--- | :--- | :--- |
| **Mã định danh (`Skin Id` / `Item Id`)** | Phải **viết thường, không dấu, khớp 100%** với cột `name` trên Database Backend (ví dụ `reiny_forest`). | Bấm Mua sẽ báo lỗi `Vật phẩm không tồn tại hoặc đã ngừng bán`. |
| **Trường `is_active`** | Bắt buộc phải là `true` trong Database. | API `/api/items` sẽ không trả về món đồ đó. |
| **Loại tiền tệ (`currency_type`)** | Chỉ nhận 1 trong 2 giá trị: `'coins'` hoặc `'gems'`. | Server có thể không trừ tiền đúng loại ví. |
| **Ảnh đại diện (`Thumbnail`)** | Định dạng Texture Type trong Unity phải là `Sprite (2D and UI)`. | Không thể kéo vào ô Thumbnail của Skin Definition. |
| **Skin mặc định** | Luôn có `Skin Id` là `reiny_default`. | Hệ thống tự nhận diện đây là skin cơ bản của người chơi mới (miễn phí). |

---

*Tài liệu được cập nhật tự động theo phiên bản Client - Server Troll Arena 2026.*

