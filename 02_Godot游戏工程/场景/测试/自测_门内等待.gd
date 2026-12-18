extends Node
## 门内等待的无头自测；来客与特殊事件均使用独立 ASCII 测试 ID。

const 店铺场景 = preload("res://场景/玩法/店铺.tscn")
const 来客计划组件 = preload("res://组件/每日来客计划.gd")
const 门位置 := Vector2(320, 120)
const 等15分钟位置 := Vector2(312, 96)
const 等1小时位置 := Vector2(312, 121)
const 提前关门位置 := Vector2(312, 146)
const 取消位置 := Vector2(100, 300)

var _失败数 := 0
var 店铺: Control
var 中断记录: Array = []


func _ready() -> void:
	await _测试固定等待()
	await _测试营业结束中断()
	await _测试来客中断()
	await _测试特殊事件中断()
	await _测试提前关门与重开()
	await _测试输入阻断()
	if _失败数 == 0:
		print("门内等待自测通过")
		get_tree().quit(0)
	else:
		push_error("门内等待自测失败：%d 项未通过" % _失败数)
		get_tree().quit(1)


func _新建店铺(开始分钟: int, 营业小时: int) -> void:
	if is_instance_valid(店铺):
		remove_child(店铺)
		店铺.queue_free()
	TimeState.当前天数 = 1
	TimeState.设置分钟(开始分钟)
	店铺 = 店铺场景.instantiate()
	add_child(店铺)
	店铺.设置营业时长(营业小时)
	店铺.等待中断.connect(_记录等待中断)
	中断记录.clear()
	await get_tree().process_frame
	_真实点击(门位置)
	_断言(店铺._营业中 and not 店铺.等客遮罩.visible, "闭门真实点击正常开门")


func _测试固定等待() -> void:
	await _新建店铺(8 * 60, 3)
	_真实点击(门位置)
	_真实点击(等15分钟位置)
	_断言(TimeState.当前分钟 == 8 * 60 + 15, "等15分钟准确推进 15 个游戏分钟")
	_断言(店铺._已经过分钟 == 15, "等15分钟同步累计营业分钟")
	_断言(店铺._营业中 and not 店铺._等待中 and not 店铺.等客遮罩.visible, "固定等待结束后交还控制")
	_断言(中断记录.is_empty(), "固定等待正常完成不属于事件中断")
	_真实点击(门位置)
	_真实点击(等1小时位置)
	_断言(TimeState.当前分钟 == 9 * 60 + 15, "等1小时准确推进 60 个游戏分钟")
	_断言(店铺._已经过分钟 == 75, "连续等待保留累计营业分钟")
	_断言(中断记录.is_empty(), "60 分钟正常等待不发出中断")


func _测试营业结束中断() -> void:
	await _新建店铺(8 * 60, 1)
	_真实点击(门位置)
	_真实点击(等15分钟位置)
	_真实点击(门位置)
	_真实点击(等1小时位置)
	_断言(TimeState.当前分钟 == 9 * 60, "选择1小时时只推进剩余45分钟")
	_断言(店铺._已经过分钟 == 60 and 店铺._已到收摊时间, "1小时等待准确在营业结束时中断")
	_断言(店铺._营业中 and 店铺.开门场景.visible and not 店铺.门点击.disabled, "收摊后店门仍开且可以点击")
	_断言(中断记录.size() == 1 and 中断记录[0]["原因"] == "营业结束", "营业结束只发出一次等待中断")
	_真实点击(门位置)
	_断言(not 店铺._营业中 and not 店铺.等客遮罩.visible, "到点后真实点击门直接关门")


func _测试来客中断() -> void:
	await _新建店铺(8 * 60, 2)
	var 骰次: Array = [0]
	var 骰值 := func() -> float:
		骰次[0] += 1
		return 0.0
	店铺.来客计划 = 来客计划组件.new([
		{"id": "test_visitor", "基础概率": 1.0, "修正们": [], "到访分钟": 8 * 60 + 10},
	], 骰值)
	_真实点击(门位置)
	_真实点击(等1小时位置)
	_断言(TimeState.当前分钟 == 8 * 60 + 10, "来客在计划的准确分钟中断等待")
	_断言(店铺._已经过分钟 == 10 and not 店铺._等待中 and not 店铺.等客遮罩.visible, "来客中断立即停表并恢复输入")
	_断言(中断记录.size() == 1 and 中断记录[0]["原因"] == "来客", "来客只发出一次中断信号")
	_断言(中断记录[0]["数据"] == ["test_visitor"], "来客中断数据只包含 ASCII ID")
	_断言(not 店铺.客人框.visible and not 店铺.需求气泡.visible and 店铺.立绘.texture == null, "等待来客不调用或显示人物")
	_真实点击(门位置)
	_真实点击(等15分钟位置)
	_断言(TimeState.当前分钟 == 8 * 60 + 25, "来客处理后可以继续等待")
	_断言(中断记录.size() == 1 and 骰次[0] == 1, "同一计划来客不重复触发也不重新掷骰")


func _测试特殊事件中断() -> void:
	await _新建店铺(8 * 60, 2)
	var 检查分钟: Array = []
	店铺.特殊事件检查 = func(天数: int, 分钟: int):
		检查分钟.append(分钟)
		if 天数 == 1 and 分钟 == 8 * 60 + 7:
			return {"id": "test_event"}
		return null
	_真实点击(门位置)
	_真实点击(等1小时位置)
	_断言(TimeState.当前分钟 == 8 * 60 + 7 and 检查分钟.size() == 7, "特殊事件回调逐分钟执行并在发生时停止")
	_断言(中断记录.size() == 1 and 中断记录[0]["原因"] == "特殊事件", "特殊事件只发出一次中断")
	_断言(中断记录[0]["数据"] == {"id": "test_event"}, "特殊事件数据原样交给接入方")
	_断言(not 店铺._等待中 and not 店铺.等客遮罩.visible, "特殊事件中断后交还控制")


func _测试提前关门与重开() -> void:
	await _新建店铺(8 * 60, 2)
	var 骰次: Array = [0]
	var 骰值 := func() -> float:
		骰次[0] += 1
		return 0.0
	店铺.来客计划 = 来客计划组件.new([
		{"id": "test_persistent", "基础概率": 1.0, "修正们": [], "到访分钟": 10 * 60},
	], 骰值)
	_真实点击(门位置)
	_真实点击(等15分钟位置)
	var 计划快照: Array = 店铺.来客计划.获取计划(TimeState.当前天数)
	_断言(骰次[0] == 1 and 店铺._已经过分钟 == 15, "首次等待生成当天计划并累计营业时长")
	_真实点击(门位置)
	_真实点击(提前关门位置)
	_断言(not 店铺._营业中 and not 店铺.等客遮罩.visible, "提前关门按钮直接关店并关闭菜单")
	_断言(TimeState.当前分钟 == 8 * 60 + 15 and 店铺._已经过分钟 == 15, "提前关门不推进时间也不清零营业分钟")
	TimeState.推进分钟(5)
	_断言(店铺._已经过分钟 == 15, "闭门经过的时间不计入营业时长")
	_真实点击(门位置)
	_断言(店铺._营业中 and 店铺._已经过分钟 == 15 and 店铺._上次分钟 == 8 * 60 + 20, "重新开门只重置计时基准")
	_断言(店铺.来客计划.获取计划(TimeState.当前天数) == 计划快照 and 骰次[0] == 1, "提前关门和重开不刷新当天计划")
	_真实点击(门位置)
	_真实点击(等15分钟位置)
	_断言(TimeState.当前分钟 == 8 * 60 + 35 and 店铺._已经过分钟 == 30, "重开后继续累计当天已经营时间")
	_断言(骰次[0] == 1 and 中断记录.is_empty(), "后续等待仍复用原计划且没有伪造事件")


func _测试输入阻断() -> void:
	await _新建店铺(8 * 60, 2)
	_真实点击(门位置)
	_断言(店铺.等客遮罩.visible and 店铺.等客菜单.visible, "菜单未选择时显示全屏遮罩与按钮")
	_验证入口均被阻断()
	_真实点击(取消位置)
	_断言(not 店铺.等客遮罩.visible and 店铺._营业中, "点击菜单外任意位置可取消并恢复其它操作")
	_真实点击(Vector2(24, 24))
	_断言(店铺.暂停遮罩.visible, "取消后暂停入口立即恢复")
	_真实点击(Vector2(320, 108))
	_断言(not 店铺.暂停遮罩.visible, "正常关闭暂停页后输入保持恢复")

	var 已检查: Array = [false]
	店铺.特殊事件检查 = func(_天数: int, _分钟: int):
		if not 已检查[0]:
			已检查[0] = true
			_断言(店铺._等待中 and 店铺.等客遮罩.visible and not 店铺.等客菜单.visible, "等待中保留全屏遮罩并隐藏菜单按钮")
			_验证入口均被阻断()
		return null
	_真实点击(门位置)
	_真实点击(等15分钟位置)
	_断言(已检查[0] and TimeState.当前分钟 == 8 * 60 + 15, "等待中的输入探针已执行且等待正常结束")
	_断言(not 店铺.等客遮罩.visible, "等待结束后全屏输入遮罩关闭")
	_真实点击(Vector2(270, 352))
	_断言(店铺.背包面板.visible, "等待结束后背包真实点击恢复")
	if 店铺._背包补间 and 店铺._背包补间.is_running():
		await 店铺._背包补间.finished
	_真实点击(Vector2(270, 273))
	if 店铺._背包补间 and 店铺._背包补间.is_running():
		await 店铺._背包补间.finished
	_断言(not 店铺.背包面板.visible, "背包正常关闭后输入状态无残留")


func _验证入口均被阻断() -> void:
	店铺._打开背包()
	店铺._打开箱子背包()
	店铺._打开合成页()
	店铺._打开外出()
	店铺._打开睡觉面板()
	店铺._打开暂停()
	店铺._开始拖拽(Vector2(180, 222))
	_断言(not 店铺.背包面板.visible and not 店铺.箱子背包面板.visible and not 店铺.合成页面.visible, "遮罩与入口守卫阻断背包、箱子和合成")
	_断言(not 店铺.店外页面.visible and not 店铺.睡觉面板.visible and not 店铺.暂停遮罩.visible, "遮罩与入口守卫阻断外出、睡觉和暂停")
	_断言(店铺._拖拽道具 == null, "等待遮罩与拖拽守卫阻断道具拖放")


func _真实点击(位置: Vector2) -> void:
	_鼠标键(位置, true)
	_鼠标键(位置, false)


func _鼠标键(位置: Vector2, 按下: bool) -> void:
	var 键 := InputEventMouseButton.new()
	键.button_index = MOUSE_BUTTON_LEFT
	键.button_mask = MOUSE_BUTTON_MASK_LEFT if 按下 else 0
	键.pressed = 按下
	键.position = 位置
	键.global_position = 位置
	店铺.get_viewport().push_input(键, true)


func _记录等待中断(原因: String, 数据: Variant) -> void:
	中断记录.append({"原因": 原因, "数据": 数据})


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("  [通过] %s" % 说明)
	else:
		_失败数 += 1
		push_error("  [失败] %s" % 说明)
