extends Node
## 账本无头自测；存档使用独立 ASCII 路径，结束后清理。

const 账本场景 = preload("res://场景/玩法/账本界面.tscn")
const 测试存档 := "res://.godot/ledger_selftest_ascii.dat"

var _失败 := 0


class 输入探针:
	extends Control
	var 点击数 := 0

	func _gui_input(event: InputEvent) -> void:
		if event is InputEventMouseButton and event.pressed:
			点击数 += 1


func _ready() -> void:
	_清理存档()
	var 底层 := 输入探针.new()
	底层.name = "底层输入探针"
	底层.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(底层)
	底层.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var 账本 := 账本场景.instantiate()
	账本.存档路径 = 测试存档
	add_child(账本)
	await get_tree().process_frame
	账本.打开()
	_检查(账本.visible and 账本.获取页数() == 1 and 账本.当前页 == 0, "打开后为一页空白账本")
	_检查(_图像全透明(账本._页面[0]), "初始页完全透明")

	账本.选择工具("黑笔")
	_点绘(账本, Vector2(4, 4))
	账本.选择工具("红笔")
	_点绘(账本, Vector2(8, 4))
	账本.选择工具("蓝笔")
	_点绘(账本, Vector2(12, 4))
	_检查(账本._页面[0].get_pixel(4, 4) == Color.BLACK, "黑笔写入黑色像素")
	_检查(账本._页面[0].get_pixel(8, 4) == Color.RED, "红笔写入红色像素")
	_检查(账本._页面[0].get_pixel(12, 4) == Color.BLUE, "蓝笔写入蓝色像素")

	账本.选择工具("黑笔")
	账本.开始绘制(Vector2(5, 20))
	账本.继续绘制(Vector2(15, 20))
	账本.结束绘制()
	var 连续 := true
	for x in range(5, 16):
		连续 = 连续 and 账本._页面[0].get_pixel(x, 20) == Color.BLACK
	_检查(连续, "一次跨像素拖动插值为连续线段")

	账本.选择工具("橡皮")
	_点绘(账本, Vector2(8, 4))
	_检查(账本._页面[0].get_pixel(8, 4).a == 0.0, "橡皮写入透明而不是纸色")
	_检查(账本._页面[0].get_pixel(4, 4) == Color.BLACK and 账本._页面[0].get_pixel(12, 4) == Color.BLUE, "橡皮不影响范围外像素")

	# 通过真实视口输入验证显示坐标到 200×120 像素坐标的映射。
	账本.选择工具("红笔")
	var 画布: TextureRect = 账本._画布显示
	var 像素 := Vector2i(30, 10)
	var 比例 := 画布.size / Vector2(账本._像素尺寸)
	var 显示位置 := 画布.global_position + (Vector2(像素) + Vector2(0.5, 0.5)) * 比例
	_鼠标键(显示位置, true)
	_鼠标键(显示位置, false)
	_检查(账本._页面[0].get_pixelv(像素) == Color.RED, "输入事件准确映射到目标像素")
	_检查(账本._页面[0].get_pixel(31, 10).a == 0.0, "整数最近邻画布不偏移到相邻像素")

	账本.下一页()
	_检查(账本.当前页 == 1 and 账本.获取页数() == 2, "尾页后翻新增第二页")
	_检查(_图像全透明(账本._页面[1]), "新增页为空白透明页")
	_检查(账本._页码.text == "第 2 / 2 页", "页码随翻页更新")
	账本.选择工具("蓝笔")
	_点绘(账本, Vector2(20, 30))
	账本.上一页()
	_检查(账本.当前页 == 0 and 账本._页面[0].get_pixel(30, 10) == Color.RED, "返回前页保留原像素")
	账本.下一页()
	_检查(账本.当前页 == 1 and 账本._页面[1].get_pixel(20, 30) == Color.BLUE, "再次后翻保留第二页像素")

	账本.下一页()
	账本.选择工具("红笔")
	_点绘(账本, Vector2(40, 40))
	账本.上一页()
	_检查(账本._页面[1].get_pixel(20, 30) == Color.BLUE, "第三页操作不改动第二页")
	账本.下一页()
	_检查(账本.当前页 == 2 and 账本.获取页数() == 3, "各页独立并记住尾页")
	账本.关闭()
	_检查(not 账本.visible, "关闭隐藏全屏账本")
	账本.打开()
	_检查(账本.visible and 账本.当前页 == 2 and 账本.获取页数() == 3, "同实例关闭重开保持当前页和页数")
	_检查(账本._页面[2].get_pixel(40, 40) == Color.RED, "同实例重开保留绘制内容")

	var 重载 := 账本场景.instantiate()
	重载.存档路径 = 测试存档
	add_child(重载)
	await get_tree().process_frame
	重载.打开()
	_检查(重载.当前页 == 账本.当前页 and 重载.获取页数() == 账本.获取页数(), "新实例从磁盘重载当前页和全部页数")
	_检查(_全部图像一致(账本, 重载), "新实例从磁盘重载的所有页像素完全一致")

	var 快照: Array[PackedByteArray] = []
	for 图像 in 重载._页面:
		快照.append(图像.get_data())
	var 快照页: int = 重载.当前页
	写入坏版本()
	_检查(not 重载._加载存档(), "拒绝错误版本存档")
	_检查(_符合快照(重载, 快照, 快照页), "错误版本不破坏已打开内存")
	写入坏页数()
	_检查(not 重载._加载存档(), "拒绝非法页数存档")
	_检查(_符合快照(重载, 快照, 快照页), "非法页数不破坏已打开内存")
	写入坏图像()
	var 旧错误输出 := Engine.print_error_messages
	Engine.print_error_messages = false
	var 坏图像结果: bool = 重载._加载存档()
	Engine.print_error_messages = 旧错误输出
	_检查(not 坏图像结果, "拒绝损坏 PNG 缓冲")
	_检查(_符合快照(重载, 快照, 快照页), "损坏 PNG 不破坏已打开内存")

	# 两个账本叠放时也只能由最上层接收；关闭后才允许底层响应。
	var 重载关闭: Button = 重载.get_node("账本美术/关闭")
	_点击(重载关闭.get_global_rect().get_center())
	_检查(not 重载.visible and 底层.点击数 == 0, "最上层关闭按钮可用且背景输入不穿透")
	var 账本关闭: Button = 账本.get_node("账本美术/关闭")
	_点击(账本关闭.get_global_rect().get_center())
	_检查(not 账本.visible and 底层.点击数 == 0, "全屏遮罩在纸张外也阻断背景输入")
	_点击(Vector2(20, 340))
	_检查(底层.点击数 == 1, "账本全部关闭后底层恢复接收输入")

	_清理存档()
	print("RESULT  ", "账本自测全部通过" if _失败 == 0 else "%d 项失败" % _失败)
	get_tree().quit(0 if _失败 == 0 else 1)


func _点绘(账本: Control, 坐标: Vector2) -> void:
	账本.开始绘制(坐标)
	账本.结束绘制()


func _鼠标键(位置: Vector2, 按下: bool) -> void:
	var 键 := InputEventMouseButton.new()
	键.button_index = MOUSE_BUTTON_LEFT
	键.pressed = 按下
	键.position = 位置
	键.global_position = 位置
	get_viewport().push_input(键, true)


func _点击(位置: Vector2) -> void:
	_鼠标键(位置, true)
	_鼠标键(位置, false)


func _图像全透明(图像: Image) -> bool:
	for y in 图像.get_height():
		for x in 图像.get_width():
			if 图像.get_pixel(x, y).a != 0.0:
				return false
	return true


func _全部图像一致(甲: Control, 乙: Control) -> bool:
	if 甲._页面.size() != 乙._页面.size():
		return false
	for 序号 in 甲._页面.size():
		var 图甲: Image = 甲._页面[序号]
		var 图乙: Image = 乙._页面[序号]
		if 图甲.get_size() != 图乙.get_size() or 图甲.get_format() != 图乙.get_format():
			return false
		if 图甲.get_data() != 图乙.get_data():
			return false
	return true


func _符合快照(账本: Control, 快照: Array[PackedByteArray], 页码: int) -> bool:
	if 账本.当前页 != 页码 or 账本._页面.size() != 快照.size():
		return false
	for 序号 in 快照.size():
		if 账本._页面[序号].get_data() != 快照[序号]:
			return false
	return true


func 写入坏版本() -> void:
	var 文件 := FileAccess.open(测试存档, FileAccess.WRITE)
	文件.store_buffer("LEDGER01".to_ascii_buffer())
	文件.store_32(999)
	文件.store_32(0)
	文件.store_32(1)
	文件.close()


func 写入坏页数() -> void:
	var 文件 := FileAccess.open(测试存档, FileAccess.WRITE)
	文件.store_buffer("LEDGER01".to_ascii_buffer())
	文件.store_32(1)
	文件.store_32(0)
	文件.store_32(0)
	文件.close()


func 写入坏图像() -> void:
	var 文件 := FileAccess.open(测试存档, FileAccess.WRITE)
	文件.store_buffer("LEDGER01".to_ascii_buffer())
	文件.store_32(1)
	文件.store_32(0)
	文件.store_32(1)
	文件.store_32(4)
	文件.store_string("NOPE")
	文件.close()


func _清理存档() -> void:
	for 路径 in [测试存档, 测试存档 + ".tmp"]:
		if FileAccess.file_exists(路径):
			DirAccess.remove_absolute(路径)


func _检查(条件: bool, 说明: String) -> void:
	if 条件:
		print("PASS  ", 说明)
	else:
		_失败 += 1
		print("FAIL  ", 说明)
