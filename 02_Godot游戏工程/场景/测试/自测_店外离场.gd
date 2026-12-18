extends Node
## NPC 从店外地图任意边缘离场的无头自测；只验证后台，不放置人物素材。

const 店外场景 = preload("res://场景/玩法/店外.tscn")

var _失败 := 0


func _ready() -> void:
	var 店外: Control = 店外场景.instantiate()
	add_child(店外)
	await get_tree().process_frame
	var 记录: Array = []
	店外.NPC离场.connect(func(编号: String, 方向: String) -> void:
		记录.append({"编号": 编号, "方向": 方向})
	)

	_断言(not 店外.登记NPC("bad_中文", Vector2(100, 100)), "非ASCII编号不能登记")
	_断言(not 店外.移动NPC("missing_npc", Vector2(-1, 100)), "未登记NPC不会直接离场")
	_断言(店外.登记NPC("inside_npc", Vector2(100, 100)), "ASCII编号可登记")
	_断言(not 店外.移动NPC("inside_npc", Vector2(0, 360)), "左边界上的点仍算图内")
	_断言(not 店外.移动NPC("inside_npc", Vector2(2560, 1080)), "右下边界上的点仍算图内")
	_断言(not 店外.NPC已离开("inside_npc"), "图内移动不会记离场")

	var 用例 := [
		{"编号": "leave_left", "位置": Vector2(-1, 100), "方向": "左"},
		{"编号": "leave_right", "位置": Vector2(2561, 100), "方向": "右"},
		{"编号": "leave_top", "位置": Vector2(100, -1), "方向": "上"},
		{"编号": "leave_bottom", "位置": Vector2(100, 1081), "方向": "下"},
	]
	for 用例项 in 用例:
		var 编号: String = 用例项["编号"]
		_断言(店外.登记NPC(编号, Vector2(100, 100)), "%s可登记" % 编号)
		_断言(店外.移动NPC(编号, 用例项["位置"]), "%s越界后记为离场" % 编号)
		_断言(店外.NPC已离开(编号), "%s可查询已离开" % 编号)
		_断言(店外.获取NPC离场方向(编号) == 用例项["方向"], "%s离场方向正确" % 编号)
		_断言(not 店外.移动NPC(编号, Vector2(100, 100)), "%s离场后不能重复移动" % 编号)
	_断言(记录.size() == 4, "四个方向各发出一次离场信号")
	_断言(not 店外.NPC已离开("inside_npc"), "其他NPC不受别人离场影响")

	_断言(店外.登记NPC("leave_left", Vector2(50, 50)), "重新登记可再次入场")
	_断言(not 店外.NPC已离开("leave_left"), "重新登记会清除旧离场记录")
	_断言(not 店外.移动NPC("leave_left", Vector2(60, 60)), "重新入场后可在图内移动")
	_断言(记录.size() == 4, "重新入场和图内移动不重复发离场信号")

	if _失败 == 0:
		print("店外离场自测通过")
	else:
		push_error("店外离场自测失败：%d 项" % _失败)
	get_tree().quit(0 if _失败 == 0 else 1)


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("PASS  ", 说明)
	else:
		_失败 += 1
		push_error("FAIL  " + 说明)
