extends Node
## 店铺门外背景、室内色调与全局时间的无头自测。

const 时间数据 = preload("res://数据/时间表.gd")

var _失败数 := 0


func _ready() -> void:
	# 先在店铺实例化前核对全部边界，避免额外触发场景过渡。
	var 边界用例 := [
		{"分钟": 0, "时段": "晚上"},
		{"分钟": 3 * 60 - 1, "时段": "晚上"},
		{"分钟": 3 * 60, "时段": "早上"},
		{"分钟": 11 * 60 - 1, "时段": "早上"},
		{"分钟": 11 * 60, "时段": "中午"},
		{"分钟": 13 * 60 - 1, "时段": "中午"},
		{"分钟": 13 * 60, "时段": "下午"},
		{"分钟": 20 * 60 - 1, "时段": "下午"},
		{"分钟": 20 * 60, "时段": "晚上"},
		{"分钟": 24 * 60 - 1, "时段": "晚上"},
	]
	for 用例 in 边界用例:
		TimeState.设置分钟(用例["分钟"])
		_断言(TimeState.当前时段() == 用例["时段"], "%d 分钟应为%s" % [用例["分钟"], 用例["时段"]])
	TimeState.设置分钟(24 * 60 + 8 * 60)
	_断言(TimeState.当前分钟 == 8 * 60, "跨日分钟应折合到当天")

	var 店铺: Control = load("res://场景/玩法/店铺.tscn").instantiate()
	add_child(店铺)
	店铺.行动耗时分钟 = 0
	await get_tree().process_frame
	var 遮罩: ColorRect = 店铺.get_node("时间过渡遮罩")
	_断言(not 遮罩.visible, "初始不显示时间过渡遮罩")

	var 显示用例 := [
		{"分钟": 8 * 60, "时段": "早上"},
		{"分钟": 11 * 60, "时段": "中午"},
		{"分钟": 13 * 60, "时段": "下午"},
		{"分钟": 20 * 60, "时段": "晚上"},
		{"分钟": 24 * 60 + 3 * 60, "时段": "早上"},
	]
	for 用例 in 显示用例:
		TimeState.设置分钟(用例["分钟"])
		await _等待过渡(店铺)
		var 预期时段: String = 用例["时段"]
		for 时段 in ["早上", "中午", "下午", "晚上"]:
			var 背景: TextureRect = 店铺.get_node("门外_" + 时段)
			_断言(背景.visible == (时段 == 预期时段), "%d 分钟应只显示%s" % [用例["分钟"], 预期时段])
		var 预期色调: Color = 时间数据.室内色调表[预期时段]
		for 节点名 in ["主场景_开门", "主场景_闭门", "客人框", "桌子_最上层", "家具_箱子", "家具_架子", "家具_架子_前"]:
			var 室内节点: CanvasItem = 店铺.get_node(节点名)
			_断言(室内节点.modulate == 预期色调, "%s应使用%s室内色调" % [节点名, 预期时段])
		for 图层 in 店铺._道具图层:
			_断言(图层.modulate == 预期色调, "道具图层 %s 应跟随%s室内色调" % [图层.name, 预期时段])
		var 占位道具: CanvasItem = 店铺._测试道具容器.get_child(0)
		# 道具自身保持白色，所在图层带色调，渲染时由父级 modulate 自动继承给以后放入的道具。
		_断言(占位道具.get_parent().modulate == 预期色调, "道具所在图层应持有%s室内色调" % 预期时段)
		_断言(占位道具.modulate == Color.WHITE, "道具自身无需单独改色即可继承%s色调" % 预期时段)
		_断言(店铺.get_node("柜台UI").modulate == Color.WHITE, "%s不应改变透明柜台UI色调" % 预期时段)
		_断言(not 遮罩.visible and 遮罩.color.a == 0.0, "%s过渡结束后遮罩隐藏" % 预期时段)

	# 10:45 安装箱子到 11:00，必须先渐黑，再换中午，最后渐亮。
	TimeState.设置分钟(10 * 60 + 45)
	店铺.行动耗时分钟 = 15
	店铺.摆出家具("箱子", false)
	店铺.摆出家具("箱子", true)
	_断言(TimeState.当前分钟 == 11 * 60, "安装家具准确推进 15 分钟")
	_断言(遮罩.visible, "跨时段立即开始渐黑过渡")
	_断言(店铺.get_node("门外_早上").visible, "渐黑开始前仍保留旧背景")
	await get_tree().create_timer(0.25).timeout
	_断言(遮罩.visible and 遮罩.color.a > 0.0 and 遮罩.color.a < 1.0, "过渡中能看到屏幕逐渐变暗")
	_断言(店铺.get_node("门外_早上").visible, "黑屏峰值前不突然替换背景")
	await _等待过渡(店铺)
	_断言(店铺.get_node("门外_中午").visible, "过渡完成后显示中午背景")
	_断言(not 遮罩.visible and 遮罩.color.a == 0.0, "换景后渐亮并隐藏遮罩")

	var 行动前 := TimeState.当前分钟
	店铺.摆出家具("箱子", true)
	_断言(TimeState.当前分钟 == 行动前, "重复显示已安装家具不推进时间")
	店铺.摆出家具("箱子", false)
	_断言(TimeState.当前分钟 == 行动前, "撤下家具不推进时间")
	店铺.摆出家具("箱子", true)
	_断言(TimeState.当前分钟 == 行动前 + 15, "重新安装家具再次推进 15 分钟")

	# 店铺拖放无论成功失败都不推进时间。
	var 道具A: ColorRect = 店铺._测试道具容器.get_child(0)
	道具A.position = Vector2(160, 212)
	道具A.size = Vector2(40, 20)
	道具A.set_meta("allow_item2", true)
	行动前 = TimeState.当前分钟
	店铺._开始拖拽(Vector2(180, 222))
	店铺._拖拽道具.position = Vector2(473, 328) - 道具A.size / 2.0
	店铺._更新高光(Vector2(473, 328))
	店铺._结束拖拽()
	_断言(道具A.get_parent() == 店铺._抽屉格[0], "店铺有效拖放实际完成")
	_断言(TimeState.当前分钟 == 行动前, "店铺移动道具不推进时间")
	var 道具B: ColorRect = 店铺._测试道具容器.get_child(0)
	行动前 = TimeState.当前分钟
	店铺._开始拖拽(Vector2(230, 228))
	店铺._拖拽道具.position = Vector2(473, 328) - 道具B.size / 2.0
	店铺._更新高光(Vector2(473, 328))
	店铺._结束拖拽()
	_断言(TimeState.当前分钟 == 行动前, "失败拖放不推进时间")

	# 合成页拖放同样不推进时间。
	道具A.reparent(店铺._箱子已放容器, false)
	道具A.position = Vector2(2, 24)
	店铺._打开合成页()
	var 合成 = 店铺.合成页面
	行动前 = TimeState.当前分钟
	合成._开始拖拽(Vector2(22, 34))
	合成._拖拽道具.position = Vector2(438, 20) - 道具A.size / 2.0
	合成._更新高光(Vector2(438, 20))
	合成._结束拖拽()
	_断言(道具A.get_parent() == 合成._材料格[0], "合成页有效拖放实际完成")
	_断言(TimeState.当前分钟 == 行动前, "合成页移动道具不推进时间")

	# 以下配方只用于测试耗时规则，不写入正式配方数据。
	var 草药 := {"id": "test_herb", "success_minutes": 5}
	行动前 = TimeState.当前分钟
	var 耗时: int = 合成.执行合成(草药, false)
	_断言(耗时 == 30 and TimeState.当前分钟 == 行动前 + 30, "未知普通配方失败按 15 分钟双倍扣 30 分钟")
	_断言(not 合成.已知配方.get("test_herb", false), "未知配方失败后仍未学会")
	行动前 = TimeState.当前分钟
	耗时 = 合成.执行合成(草药, false)
	_断言(耗时 == 30 and TimeState.当前分钟 == 行动前 + 30, "仍不知道配方时再次尝试仍按双倍耗时")
	合成.标记配方已知("test_herb")
	行动前 = TimeState.当前分钟
	耗时 = 合成.执行合成(草药, false)
	_断言(耗时 == 15 and TimeState.当前分钟 == 行动前 + 15, "听说或已知配方失败恢复普通 15 分钟")
	行动前 = TimeState.当前分钟
	耗时 = 合成.执行合成(草药, true)
	_断言(耗时 == 5 and TimeState.当前分钟 == 行动前 + 5, "已知草药配方成功按自身 5 分钟耗时")

	var 木棒 := {"id": "test_club", "success_minutes": 15}
	行动前 = TimeState.当前分钟
	耗时 = 合成.执行合成(木棒, true)
	_断言(耗时 == 30 and TimeState.当前分钟 == 行动前 + 30, "未知木棒配方首次成功按 15 分钟双倍扣 30 分钟")
	await _等待过渡(店铺)
	_断言(合成.已知配方.get("test_club", false), "成功合成后学会配方")
	行动前 = TimeState.当前分钟
	耗时 = 合成.执行合成(木棒, true)
	_断言(耗时 == 15 and TimeState.当前分钟 == 行动前 + 15, "学会后木棒配方恢复正常 15 分钟")

	var 大型 := {"id": "test_large", "success_minutes": 40, "large": true}
	行动前 = TimeState.当前分钟
	耗时 = 合成.执行合成(大型, false)
	_断言(耗时 == 60 and TimeState.当前分钟 == 行动前 + 60, "未知大型配方失败按 30 分钟双倍扣 60 分钟")
	合成.标记配方已知("test_large")
	行动前 = TimeState.当前分钟
	耗时 = 合成.执行合成(大型, false)
	_断言(耗时 == 30 and TimeState.当前分钟 == 行动前 + 30, "已知大型配方失败恢复 30 分钟")
	合成.关闭()
	店铺.设置营业时长(8)
	_断言(店铺.营业时长小时 == 8, "营业时长可选择 8 小时")

	if _失败数 == 0:
		print("时间切换自测通过")
		get_tree().quit(0)
	else:
		push_error("时间切换自测失败：%d 项未通过" % _失败数)
		get_tree().quit(1)


func _等待过渡(店铺: Control) -> void:
	if 店铺._时段补间 and 店铺._时段补间.is_running():
		await 店铺._时段补间.finished


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("  [通过] %s" % 说明)
	else:
		_失败数 += 1
		push_error("  [失败] %s" % 说明)
