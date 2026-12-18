extends Node
## 营业时间输入与自动睡到下一次开门的无头自测。

const 店铺场景 = preload("res://场景/玩法/店铺.tscn")
var _失败 := 0
var 店铺: Control


func _ready() -> void:
	await _用例(8 * 60 + 15, 9, 20, 9 * 60, 11, 1, 45)
	await _用例(20 * 60, 8, 20, 8 * 60, 12, 2, 12 * 60)
	await _用例(8 * 60, 8, 20, 8 * 60, 12, 2, 24 * 60)
	await _测试输入校验()
	if _失败 == 0:
		print("睡觉时间自测通过")
	else:
		push_error("睡觉时间自测失败：%d 项" % _失败)
	get_tree().quit(0 if _失败 == 0 else 1)


func _新建店铺(当前分钟: int) -> void:
	if is_instance_valid(店铺):
		remove_child(店铺)
		店铺.queue_free()
		await get_tree().process_frame
	TimeState.当前天数 = 1
	TimeState.设置分钟(当前分钟)
	店铺 = 店铺场景.instantiate()
	add_child(店铺)
	await get_tree().process_frame


func _填时间(开门: String, 打烊: String) -> void:
	var 开门输入: LineEdit = 店铺.get_node("睡觉面板/睡觉时间图/开门输入")
	var 打烊输入: LineEdit = 店铺.get_node("睡觉面板/睡觉时间图/打烊输入")
	开门输入.text = 开门
	开门输入.text_changed.emit(开门)
	打烊输入.text = 打烊
	打烊输入.text_changed.emit(打烊)


func _用例(当前分钟: int, 开门: int, 打烊: int, 目标分钟: int, 营业小时: int, 目标天数: int, 睡眠分钟: int) -> void:
	await _新建店铺(当前分钟)
	店铺._打开睡觉面板()
	_填时间(str(开门), str(打烊))
	_断言(not 店铺.get_node("睡觉面板/睡觉时间图/确认").disabled, "%d→%d 的营业时间可确认" % [开门, 打烊])
	店铺._确认睡觉()
	_断言(店铺._睡觉分钟 == 睡眠分钟, "自动计算睡眠为%d分钟" % 睡眠分钟)
	if 店铺._时段补间 and 店铺._时段补间.is_running():
		await 店铺._时段补间.finished
	_断言(TimeState.当前分钟 == 目标分钟 and TimeState.当前天数 == 目标天数, "睡到第%d天%d分" % [目标天数, 目标分钟])
	_断言(店铺.营业时长小时 == 营业小时 and not 店铺._营业中 and not 店铺._已到收摊时间, "应用%d小时营业时长并保持闭门" % 营业小时)


func _测试输入校验() -> void:
	await _新建店铺(8 * 60)
	店铺._打开睡觉面板()
	var 确认: Button = 店铺.get_node("睡觉面板/睡觉时间图/确认")
	_断言(确认.disabled, "空白营业时间不能确认")
	_填时间("24", "20")
	_断言(确认.disabled, "超出23小时不能确认")
	_填时间("9", "9")
	_断言(确认.disabled, "开门等于打烊不能确认")
	_填时间("9", "20")
	_断言(not 确认.disabled, "0–23且不同小时可以确认")
	var 行动前 := TimeState.当前分钟
	店铺._关闭睡觉面板()
	_断言(TimeState.当前分钟 == 行动前, "取消不推进时间")
	店铺._打开睡觉面板()
	_断言(确认.disabled, "重新打开清空上次输入")


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("PASS  ", 说明)
	else:
		_失败 += 1
		print("FAIL  ", 说明)
