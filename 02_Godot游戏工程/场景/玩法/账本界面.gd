extends Control
## 纯手绘账本：逻辑与独立美术场景分离，画布内容只来自玩家绘制。

const 存档版本 := 1
const 文件魔数 := "LEDGER01"
const 最大页数 := 4096
const 工具名: Array[String] = ["黑笔", "红笔", "蓝笔", "橡皮"]

var 存档路径 := "user://账本.dat"
var 当前页 := 0

var _页面: Array[Image] = []
var _像素尺寸 := Vector2i.ZERO
var _画布显示: TextureRect
var _纹理: ImageTexture
var _页码: Label
var _工具按钮 := {}
var _笔色 := {}
var _线宽 := {}
var _当前工具 := "黑笔"
var _绘制中 := false
var _上一像素 := Vector2i.ZERO


func _ready() -> void:
	var 画布节点: Control = $账本美术/画布
	_像素尺寸 = 画布节点.get_meta("pixel_size")
	_页码 = $账本美术/页码
	for 名称 in 工具名:
		var 按钮: Button = $账本美术.get_node(名称)
		_工具按钮[名称] = 按钮
		_笔色[名称] = 按钮.get_meta("pen_color")
		_线宽[名称] = int(按钮.get_meta("line_width"))
		按钮.pressed.connect(选择工具.bind(名称))
	$账本美术/上一页.pressed.connect(上一页)
	$账本美术/下一页.pressed.connect(下一页)
	$账本美术/关闭.pressed.connect(关闭)

	_画布显示 = TextureRect.new()
	_画布显示.name = "像素画布"
	_画布显示.mouse_filter = Control.MOUSE_FILTER_STOP
	_画布显示.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	_画布显示.stretch_mode = TextureRect.STRETCH_SCALE
	_画布显示.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	画布节点.add_child(_画布显示)
	_画布显示.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_画布显示.gui_input.connect(_画布输入)
	_页面.append(_空白图像())
	_刷新画布()


func 打开() -> void:
	if visible:
		return
	visible = true
	_加载存档()
	_刷新画布()


func 关闭() -> void:
	if not visible:
		return
	if _绘制中:
		结束绘制()
	保存()
	visible = false


func 获取页数() -> int:
	return _页面.size()


func 选择工具(名称: String) -> void:
	if not 名称 in 工具名:
		return
	_当前工具 = 名称
	for 工具 in _工具按钮:
		var 按钮: Button = _工具按钮[工具]
		按钮.button_pressed = 工具 == _当前工具


func 开始绘制(像素坐标: Vector2) -> void:
	if not visible or _页面.is_empty():
		return
	_绘制中 = true
	_上一像素 = _限制像素(像素坐标)
	_盖章(_上一像素)
	_更新纹理()


func 继续绘制(像素坐标: Vector2) -> void:
	if not _绘制中:
		return
	var 当前像素 := _限制像素(像素坐标)
	_画连续线段(_上一像素, 当前像素)
	_上一像素 = 当前像素
	_更新纹理()


func 结束绘制() -> void:
	if not _绘制中:
		return
	_绘制中 = false
	保存()


func 上一页() -> void:
	if not visible or 当前页 <= 0:
		return
	if _绘制中:
		结束绘制()
	else:
		保存()
	当前页 -= 1
	_刷新画布()
	保存()


func 下一页() -> void:
	if not visible or _页面.is_empty():
		return
	if _绘制中:
		结束绘制()
	else:
		保存()
	if 当前页 == _页面.size() - 1:
		_页面.append(_空白图像())
	当前页 += 1
	_刷新画布()
	保存()


func 保存() -> bool:
	if _页面.is_empty() or 当前页 < 0 or 当前页 >= _页面.size():
		return false
	var 目录 := 存档路径.get_base_dir()
	if not DirAccess.dir_exists_absolute(目录):
		if DirAccess.make_dir_recursive_absolute(目录) != OK:
			return false
	var 临时路径 := 存档路径 + ".tmp"
	var 文件 := FileAccess.open(临时路径, FileAccess.WRITE)
	if 文件 == null:
		return false
	文件.store_buffer(文件魔数.to_ascii_buffer())
	文件.store_32(存档版本)
	文件.store_32(当前页)
	文件.store_32(_页面.size())
	for 图像 in _页面:
		var png := 图像.save_png_to_buffer()
		if png.is_empty():
			文件.close()
			DirAccess.remove_absolute(临时路径)
			return false
		文件.store_32(png.size())
		文件.store_buffer(png)
	文件.flush()
	var 写入错误 := 文件.get_error()
	文件.close()
	if 写入错误 != OK:
		DirAccess.remove_absolute(临时路径)
		return false
	if DirAccess.rename_absolute(临时路径, 存档路径) == OK:
		return true
	# 某些平台不允许重命名覆盖；临时文件仍作为完整数据来源。
	if DirAccess.copy_absolute(临时路径, 存档路径) != OK:
		DirAccess.remove_absolute(临时路径)
		return false
	DirAccess.remove_absolute(临时路径)
	return true


func _加载存档() -> bool:
	if not FileAccess.file_exists(存档路径):
		return false
	var 文件 := FileAccess.open(存档路径, FileAccess.READ)
	if 文件 == null or 文件.get_length() < 20:
		return false
	if 文件.get_buffer(文件魔数.length()) != 文件魔数.to_ascii_buffer():
		return false
	if 文件.get_32() != 存档版本:
		return false
	var 新当前页 := 文件.get_32()
	var 新页数 := 文件.get_32()
	if 新页数 < 1 or 新页数 > 最大页数 or 新当前页 < 0 or 新当前页 >= 新页数:
		return false
	var 新页面: Array[Image] = []
	for 序号 in 新页数:
		if 文件.get_length() - 文件.get_position() < 4:
			return false
		var png长度 := 文件.get_32()
		if png长度 <= 0 or png长度 > 文件.get_length() - 文件.get_position():
			return false
		var 图像 := Image.new()
		if 图像.load_png_from_buffer(文件.get_buffer(png长度)) != OK:
			return false
		if 图像.is_empty() or 图像.get_width() != _像素尺寸.x or 图像.get_height() != _像素尺寸.y:
			return false
		if 图像.get_format() != Image.FORMAT_RGBA8:
			图像.convert(Image.FORMAT_RGBA8)
		新页面.append(图像)
	if 文件.get_position() != 文件.get_length():
		return false
	# 全部校验通过后才替换内存，坏存档不会影响当前已打开内容。
	_页面 = 新页面
	当前页 = 新当前页
	_绘制中 = false
	return true


func _空白图像() -> Image:
	var 图像 := Image.create(_像素尺寸.x, _像素尺寸.y, false, Image.FORMAT_RGBA8)
	图像.fill(Color.TRANSPARENT)
	return 图像


func _画布输入(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		if event.pressed:
			开始绘制(_显示到像素(event.position))
		else:
			结束绘制()
		_画布显示.accept_event()
	elif event is InputEventMouseMotion and _绘制中:
		继续绘制(_显示到像素(event.position))
		_画布显示.accept_event()


func _显示到像素(显示坐标: Vector2) -> Vector2:
	var 比例 := 显示坐标 / _画布显示.size
	return Vector2(
		floori(比例.x * _像素尺寸.x),
		floori(比例.y * _像素尺寸.y)
	)


func _限制像素(坐标: Vector2) -> Vector2i:
	return Vector2i(
		clampi(roundi(坐标.x), 0, _像素尺寸.x - 1),
		clampi(roundi(坐标.y), 0, _像素尺寸.y - 1)
	)


func _画连续线段(起点: Vector2i, 终点: Vector2i) -> void:
	var 差 := 终点 - 起点
	var 步数 := maxi(absi(差.x), absi(差.y))
	for 序号 in range(步数 + 1):
		var 比例 := float(序号) / maxi(步数, 1)
		var 点 := Vector2(起点).lerp(Vector2(终点), 比例)
		_盖章(Vector2i(roundi(点.x), roundi(点.y)))


func _盖章(中心: Vector2i) -> void:
	var 宽度: int = _线宽[_当前工具]
	var 半径 := floori((宽度 - 1) / 2.0)
	var 颜色: Color = Color.TRANSPARENT if _当前工具 == "橡皮" else _笔色[_当前工具]
	for x in range(-半径, 半径 + 1):
		for y in range(-半径, 半径 + 1):
			if x * x + y * y > 半径 * 半径:
				continue
			var 点 := 中心 + Vector2i(x, y)
			if 点.x >= 0 and 点.y >= 0 and 点.x < _像素尺寸.x and 点.y < _像素尺寸.y:
				_页面[当前页].set_pixel(点.x, 点.y, 颜色)


func _更新纹理() -> void:
	if _纹理 == null:
		_纹理 = ImageTexture.create_from_image(_页面[当前页])
		_画布显示.texture = _纹理
	else:
		_纹理.update(_页面[当前页])


func _刷新画布() -> void:
	_更新纹理()
	_页码.text = "第 %d / %d 页" % [当前页 + 1, _页面.size()]
	$账本美术/上一页.disabled = 当前页 == 0
	选择工具(_当前工具)
