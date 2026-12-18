extends Control
## 合成页：箱子/背包共用实际道具节点；材料与工具使用独立放置格。

const 材料框 := Rect2(417, 10, 202, 102)
const 成品框 := Rect2(417, 152, 202, 102)
const 工具框 := Rect2(339, 79, 62, 102)
const 箱子网格原点 := Vector2(2, 24)
const 背包网格原点 := Vector2(2, 279)
const 箱子禁用格 := Vector2i(15, 0)

var 店铺: Control
var 文字: Label
var _文字补间: Tween
var _当前文字 := ""

var _箱子物品: Control
var _背包物品: Control
var _拖拽层: Control
var _高光容器: Control
var _可视层: Control
var _材料格: Array[Control] = []
var _工具格: Array[Control] = []
var _成品格: Array[Control] = []
var _材料占用 := {}
var _工具占用 := {}
var _成品占用 := {}
var 已知配方 := {}

var _拖拽道具: ColorRect
var _拖拽原父: Node
var _拖拽原位 := Vector2.ZERO
var _拖拽可放 := false
var _拖拽目标区域 := ""
var _拖拽格列 := Vector2i.ZERO
var _拖拽目标格: Array[int] = []
var _拖拽锚格 := -1
var _拖拽原区域 := ""
var _拖拽原格: Array[int] = []


func _ready() -> void:
	店铺 = get_parent()
	for 名字 in ["材料", "成品", "工具"]:
		$合成美术.get_node(名字).visible = false
	# 绿色图只用于标出预测文字范围，正式页面不显示底框。
	$合成美术.get_node("文字区域").visible = false
	_创建容器与格子()
	_创建标签与虚线()
	设置可视(店铺.get_node("可视区域").visible)
	_创建文字()
	$返回.pressed.connect(关闭)


func _新建容器(父: Node, 位置: Vector2) -> Control:
	var 容器 := Control.new()
	容器.position = 位置
	容器.mouse_filter = Control.MOUSE_FILTER_IGNORE
	父.add_child(容器)
	return 容器


func _创建容器与格子() -> void:
	_箱子物品 = _新建容器(self, Vector2.ZERO)
	_箱子物品.z_index = 10
	_背包物品 = _新建容器(self, Vector2.ZERO)
	_背包物品.z_index = 10
	_生成区域格(材料框, 10, _材料格)
	_生成区域格(成品框, 10, _成品格)
	_生成区域格(工具框, 3, _工具格)
	_高光容器 = _新建容器(self, Vector2.ZERO)
	_高光容器.z_index = 30
	_拖拽层 = _新建容器(self, Vector2.ZERO)
	_拖拽层.z_index = 40


func _生成区域格(框: Rect2, 列数: int, 目标: Array[Control]) -> void:
	for 排 in 5:
		for 列 in 列数:
			var 格 := _新建容器(self, 框.position + Vector2.ONE + Vector2(列 * 20, 排 * 20))
			格.size = Vector2(20, 20)
			格.z_index = 10 + 排
			目标.append(格)


func _创建标签与虚线() -> void:
	_可视层 = _新建容器(self, Vector2.ZERO)
	_可视层.name = "可视层"
	for 框 in [材料框, 成品框]:
		_虚线框(框, self)
	_虚线框(工具框, _可视层)
	_加标签("材料", 材料框)
	_加标签("成品", 成品框)
	_加标签("工具", 工具框)


func 设置可视(开启: bool) -> void:
	_可视层.visible = 开启


func _加标签(内容: String, 框: Rect2) -> void:
	var 标签 := Label.new()
	标签.name = 内容 + "文字"
	标签.text = 内容
	标签.position = 框.position
	标签.size = 框.size
	标签.mouse_filter = Control.MOUSE_FILTER_IGNORE
	标签.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	标签.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	标签.add_theme_font_size_override("font_size", 12)
	标签.add_theme_color_override("font_color", Color(0.96, 0.9, 0.76))
	标签.add_theme_color_override("outline_color", Color.BLACK)
	标签.add_theme_constant_override("outline_size", 0)
	标签.z_index = 20
	_可视层.add_child(标签)


func _虚线框(框: Rect2, 父: Node) -> void:
	var 起 := 框.position
	var 终 := 框.end
	_虚线段(起, Vector2(终.x, 起.y), 父)
	_虚线段(Vector2(终.x, 起.y), 终, 父)
	_虚线段(终, Vector2(起.x, 终.y), 父)
	_虚线段(Vector2(起.x, 终.y), 起, 父)


func _虚线段(起: Vector2, 终: Vector2, 父: Node) -> void:
	var 长度 := 起.distance_to(终)
	var 方向 := (终 - 起) / 长度
	var 距离 := 0.0
	while 距离 < 长度:
		var 线 := Line2D.new()
		线.points = [起 + 方向 * 距离, 起 + 方向 * minf(距离 + 4.0, 长度)]
		线.width = 1.0
		线.default_color = Color(1, 0.95, 0.82, 0.75)
		线.z_index = 20
		父.add_child(线)
		距离 += 8.0


func _创建文字() -> void:
	文字 = Label.new()
	文字.position = Vector2(422, 282)
	文字.size = Vector2(192, 34)
	文字.mouse_filter = Control.MOUSE_FILTER_IGNORE
	文字.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	文字.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	文字.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	文字.add_theme_font_size_override("font_size", 10)
	文字.add_theme_color_override("font_color", Color(0.96, 0.95, 0.86))
	文字.add_theme_color_override("outline_color", Color.BLACK)
	文字.add_theme_constant_override("outline_size", 0)
	文字.z_index = 30
	add_child(文字)


func 打开() -> void:
	if visible:
		return
	visible = true
	_同步入合成储存()
	_更新预测()


func 关闭() -> void:
	if not visible:
		return
	if _拖拽道具:
		_结束拖拽()
	_同步回主界面储存()
	visible = false


func 标记配方已知(编号: String) -> void:
	if not 编号.is_empty():
		已知配方[编号] = true


func 执行合成(配方: Dictionary, 成功: bool) -> int:
	# 只结算耗时和配方知识；材料、产出与概率由正式配方逻辑处理。
	var 编号 := str(配方.get("id", ""))
	var 成功分钟 := int(配方.get("success_minutes", 0))
	if 编号.is_empty() or 成功分钟 <= 0:
		return 0
	var 大型 := bool(配方.get("large", false))
	var 默认失败分钟 := 30 if 大型 else 15
	var 耗时 := 成功分钟 if 成功 else int(配方.get("fail_minutes", 默认失败分钟))
	if not 已知配方.get(编号, false):
		耗时 *= 2
	店铺.完成行动(耗时)
	if 成功:
		标记配方已知(编号)
	return 耗时


func _同步入合成储存() -> void:
	for 道具 in 店铺._箱子已放容器.get_children():
		道具.reparent(_箱子物品, false)
	for 道具 in 店铺._已放容器.get_children():
		var 相对: Vector2 = 道具.position - 店铺.网格原点
		道具.reparent(_背包物品, false)
		道具.position = 背包网格原点 + 相对


func _同步回主界面储存() -> void:
	for 道具 in _箱子物品.get_children():
		道具.reparent(店铺._箱子已放容器, false)
	for 道具 in _背包物品.get_children():
		var 相对: Vector2 = 道具.position - 背包网格原点
		道具.reparent(店铺._已放容器, false)
		道具.position = 店铺.网格原点 + 相对


func _input(event: InputEvent) -> void:
	if not visible:
		return
	# 暂停菜单打开时合成页也不接收拖放，避免越过遮罩操作。
	if 店铺._暂停中():
		return
	if 店铺._时段补间 and 店铺._时段补间.is_running():
		return
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		if event.pressed:
			_开始拖拽(event.position)
		elif _拖拽道具:
			_结束拖拽()
	elif event is InputEventMouseMotion and _拖拽道具:
		_拖拽道具.position = event.position - _拖拽道具.size / 2.0
		_更新高光(event.position)


func _可拖道具() -> Array:
	var 列表: Array = []
	列表.append_array(_箱子物品.get_children())
	列表.append_array(_背包物品.get_children())
	for 区域 in ["材料", "工具", "成品"]:
		var 格数组 := _格数组(区域)
		for i in range(格数组.size() - 1, -1, -1):
			列表.append_array(格数组[i].get_children())
	return 列表


func _格数组(区域: String) -> Array[Control]:
	match 区域:
		"材料": return _材料格
		"工具": return _工具格
		_: return _成品格


func _占用表(区域: String) -> Dictionary:
	match 区域:
		"材料": return _材料占用
		"工具": return _工具占用
		_: return _成品占用


func _开始拖拽(位置: Vector2) -> void:
	if _拖拽道具:
		return
	for 道具 in _可拖道具():
		if Rect2(道具.global_position, 道具.size).has_point(位置):
			_拖拽道具 = 道具
			_拖拽原父 = 道具.get_parent()
			_拖拽原位 = 道具.position
			_暂存原占用(道具)
			道具.reparent(_拖拽层, false)
			道具.position = 位置 - 道具.size / 2.0
			_更新高光(位置)
			return


func _暂存原占用(道具: ColorRect) -> void:
	_拖拽原区域 = ""
	_拖拽原格.clear()
	for 区域 in ["材料", "工具", "成品"]:
		var 占用 := _占用表(区域)
		for 序号 in 占用:
			if 占用[序号] == 道具:
				_拖拽原区域 = 区域
				_拖拽原格.append(序号)
		if not _拖拽原格.is_empty():
			for 序号 in _拖拽原格:
				占用.erase(序号)
			return


func _还原原占用(道具: ColorRect) -> void:
	if _拖拽原区域.is_empty():
		return
	var 占用 := _占用表(_拖拽原区域)
	for 序号 in _拖拽原格:
		占用[序号] = 道具


func _更新高光(鼠标: Vector2) -> void:
	_清除高光()
	_拖拽可放 = false
	_拖拽目标区域 = ""
	_拖拽目标格.clear()
	_拖拽锚格 = -1
	if _处理储存(鼠标, "箱子"):
		return
	if _处理储存(鼠标, "背包"):
		return
	if _处理区域格(鼠标, "材料"):
		return
	if _处理区域格(鼠标, "工具"):
		return


func _处理储存(鼠标: Vector2, 区域: String) -> bool:
	var 原点 := 箱子网格原点 if 区域 == "箱子" else 背包网格原点
	var 列数 := 16 if 区域 == "箱子" else 12
	var 排数 := 12 if 区域 == "箱子" else 4
	if not Rect2(原点, Vector2(列数 * 20, 排数 * 20)).has_point(鼠标):
		return false
	var 宽格 := maxi(1, ceili(_拖拽道具.size.x / 20.0))
	var 高格 := maxi(1, ceili(_拖拽道具.size.y / 20.0))
	if 宽格 > 列数 or 高格 > 排数:
		return true
	var 局部 := _拖拽道具.position - 原点
	var 列 := clampi(roundi(局部.x / 20.0), 0, 列数 - 宽格)
	var 行 := clampi(roundi(局部.y / 20.0), 0, 排数 - 高格)
	for x in 宽格:
		for y in 高格:
			if 区域 == "箱子" and Vector2i(列 + x, 行 + y) == 箱子禁用格:
				return true
	_拖拽可放 = true
	_拖拽目标区域 = 区域
	_拖拽格列 = Vector2i(列, 行)
	for x in 宽格:
		for y in 高格:
			_加高光(原点 + Vector2(列 + x, 行 + y) * 20.0)
	return true


func _处理区域格(鼠标: Vector2, 区域: String) -> bool:
	var 框 := 材料框 if 区域 == "材料" else 工具框
	var 列数 := 10 if 区域 == "材料" else 3
	var 占用 := _占用表(区域)
	var 格数组 := _格数组(区域)
	var 宽格 := maxi(1, ceili(_拖拽道具.size.x / 20.0))
	var 底点 := _拖拽道具.global_position + Vector2(_拖拽道具.size.x / 2.0, _拖拽道具.size.y)
	var 工具目标排 := -1
	if 区域 == "工具":
		if not 框.has_point(鼠标):
			return false
		var 最小排 := maxi(0, ceili((_拖拽道具.size.y - 20.0) / 20.0))
		if 最小排 >= 5:
			return true
		工具目标排 = clampi(floori((底点.y - 框.position.y - 1.0) / 20.0), 最小排, 4)
	for 排 in 5:
		var 原点 := 框.position + Vector2.ONE + Vector2(0, 排 * 20)
		if 区域 == "工具" and 排 != 工具目标排:
			continue
		if 区域 == "材料" and not Rect2(原点, Vector2(列数 * 20, 20)).has_point(底点):
			continue
		if 宽格 > 列数:
			return true
		var 列 := clampi(roundi((_拖拽道具.position.x - 原点.x) / 20.0), 0, 列数 - 宽格)
		var 目标: Array[int] = []
		for 偏移 in 宽格:
			var 序号: int = 排 * 列数 + 列 + 偏移
			目标.append(序号)
			if 占用.has(序号):
				return true
		_拖拽可放 = true
		_拖拽目标区域 = 区域
		_拖拽目标格 = 目标
		_拖拽锚格 = 排 * 列数 + 列
		for 序号 in 目标:
			_加高光(格数组[序号].position)
		return true
	return false


func _加高光(位置: Vector2) -> void:
	var 格 := ColorRect.new()
	格.color = Color(1, 1, 1, 0.6)
	格.position = 位置 + Vector2.ONE
	格.size = Vector2(18, 18)
	格.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_高光容器.add_child(格)


func _结束拖拽() -> void:
	var 道具 := _拖拽道具
	_拖拽道具 = null
	_清除高光()
	var 成功 := false
	if _拖拽可放 and _拖拽目标区域 in ["箱子", "背包"]:
		var 父 := _箱子物品 if _拖拽目标区域 == "箱子" else _背包物品
		var 原点 := 箱子网格原点 if _拖拽目标区域 == "箱子" else 背包网格原点
		道具.reparent(父, false)
		道具.position = 原点 + Vector2(_拖拽格列) * 20.0
		成功 = true
	elif _拖拽可放 and _拖拽目标区域 in ["材料", "工具"]:
		var 格数组 := _格数组(_拖拽目标区域)
		var 占用 := _占用表(_拖拽目标区域)
		var 首格 := 格数组[_拖拽锚格]
		var 宽格 := maxi(1, ceili(道具.size.x / 20.0))
		道具.reparent(首格, false)
		道具.position = Vector2((宽格 * 20.0 - 道具.size.x) / 2.0, 20.0 - 道具.size.y)
		for 序号 in _拖拽目标格:
			占用[序号] = 道具
		成功 = true
	if not 成功:
		道具.reparent(_拖拽原父, false)
		道具.position = _拖拽原位
		_还原原占用(道具)
	_拖拽可放 = false
	_拖拽目标区域 = ""
	_拖拽目标格.clear()
	_拖拽锚格 = -1
	_拖拽原区域 = ""
	_拖拽原格.clear()
	_更新预测()


func _清除高光() -> void:
	for 格 in _高光容器.get_children():
		_高光容器.remove_child(格)
		格.queue_free()


func _更新预测() -> void:
	if _材料占用.is_empty() and _工具占用.is_empty():
		_设置文字("")
	else:
		# 正式配方和概率未提供前只显示字段，不编造数值。
		_设置文字("合成概率：--\n产出品质：--")


func _设置文字(内容: String) -> void:
	if _当前文字 == 内容:
		return
	_当前文字 = 内容
	if _文字补间 and _文字补间.is_valid():
		_文字补间.kill()
	文字.text = 内容
	文字.visible_characters = 0
	if 内容.is_empty():
		return
	_文字补间 = create_tween()
	_文字补间.tween_property(文字, "visible_characters", 内容.length(), 0.35).set_trans(Tween.TRANS_LINEAR)
