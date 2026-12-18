extends Node
## 架位自测：实际拖道具进各摆放块，验证层级（背板<物品<框架）与放置规则。
## 跑法：godot --headless --path <工程根> res://场景/测试/自测_架位.tscn

var _失败 := 0


func _检查(条件: bool, 说明: String) -> void:
	if 条件:
		print("PASS  ", 说明)
	else:
		_失败 += 1
		print("FAIL  ", 说明)


func _鼠标键(场景: Node, 位置: Vector2, 按下: bool) -> void:
	var 键 := InputEventMouseButton.new()
	键.button_index = MOUSE_BUTTON_LEFT
	键.pressed = 按下
	键.position = 位置
	键.global_position = 位置
	场景.get_viewport().push_input(键, true)


func _鼠标移(场景: Node, 位置: Vector2) -> void:
	var 移 := InputEventMouseMotion.new()
	移.position = 位置
	移.global_position = 位置
	场景.get_viewport().push_input(移, true)


func _拖(场景: Node, 起点: Vector2, 终点: Vector2) -> void:
	_鼠标键(场景, 起点, true)
	_鼠标移(场景, 终点)
	_鼠标键(场景, 终点, false)


func _ready() -> void:
	var 场景 := preload("res://场景/玩法/店铺.tscn").instantiate()
	add_child(场景)
	await get_tree().process_frame

	var 背板: TextureRect = 场景.get_node("家具_架子")
	var 框架: TextureRect = 场景.get_node("家具_架子_前")
	_检查(背板.z_index == 21 and 框架.z_index == 26, "背板 z21、框架 z26")
	_检查(场景._架位格层.z_index == 0, "架位容器 z0，层级不累加")

	var 道具A: ColorRect = 场景._测试道具容器.get_child(0)  # 40×20 横两格
	var 道具B: ColorRect = 场景._测试道具容器.get_child(1)  # 20×40 竖两格

	# 顶排块0（470,109 起 20×20）：道具B 竖两格可放（顶排允许两格高）
	# 道具B 底点 = 鼠标.y + 20，底点目标 (480,124) → 鼠标 (480,104)
	_拖(场景, Vector2(230, 228), Vector2(480, 104))
	_检查(道具B.get_parent() == 场景._架位格[0], "顶排块0 能放竖两格道具")
	if 道具B.get_parent() == 场景._架位格[0]:
		_检查(道具B.get_parent().z_index == 24, "顶排物品层级 z24")
		_检查(is_equal_approx(道具B.position.y + 道具B.size.y, 场景._架位格[0].size.y), "顶排所有道具只用底边所在格并底边对齐")
		_检查(场景._架位格[0].get_child_count() == 1 and 场景._架位格[3].get_child_count() == 0, "顶排高道具不额外占用下排摆放格")
		_检查(背板.z_index < 24 and 24 < 框架.z_index, "架子上永远最上，顶排物品也被盖")

	# 第二排块3（470,137 起 40×20）：道具A 横两格、一格高，可放
	# 道具A 底点 = 鼠标.y + 10，底点目标 (490,152) → 鼠标 (490,142)
	_拖(场景, Vector2(180, 222), Vector2(490, 142))
	_检查(道具A.get_parent() == 场景._架位格[3], "第二排块3 能放横两格道具")
	if 道具A.get_parent() == 场景._架位格[3]:
		_检查(道具A.get_parent().z_index == 24, "第二排物品层级 z24")
		_检查(背板.z_index < 24 and 24 < 框架.z_index, "第二排同为三层结构")

	# 第二排块4（518,137 起 20×20）：道具B 竖两格，超出一格高限制，应拒
	# 道具B 当前在块0，先按块0 中位置拖出
	_拖(场景, Vector2(480, 109), Vector2(528, 142))
	_检查(道具B.get_parent() == 场景._架位格[0], "第二排只放一格高，竖两格被弹回顶排")

	# 底排块7（474,185 起 60×20）：只收特定道具，道具B 无标注应拒
	_拖(场景, Vector2(480, 109), Vector2(500, 180))
	_检查(道具B.get_parent() == 场景._架位格[0], "底排非特定道具放不上")

	# 底排块7 宽度占格：道具A 横两格也无标注，同样放不上
	_拖(场景, Vector2(180, 222), Vector2(500, 180))
	_检查(道具A.get_parent() == 场景._架位格[3], "底排宽道具同样被拒")

	# 块6（第三排右组，首格红）：红格位道具凸出框架 z27，盖住架子
	# 道具A 当前在块3，按块3 中位置拖出到底点 (518,176) → 鼠标 (518,166)
	_拖(场景, Vector2(490, 147), Vector2(518, 166))
	_检查(道具A.get_parent() == 场景._架位格[6], "块6 能放入")
	if 道具A.get_parent() == 场景._架位格[6]:
		_检查(道具A.get_parent().z_index == 24, "块6 物品层级 z24")
		_检查(背板.z_index < 24 and 24 < 框架.z_index, "块6 物品同样在架子上之下")

	# 块3：统一三层，物品在架子上之下
	_检查(背板.z_index < 24 and 24 < 框架.z_index, "块3 物品在架子上之下")

	print("RESULT  ", "全部通过" if _失败 == 0 else "%d 项失败" % _失败)
	get_tree().quit(0 if _失败 == 0 else 1)
