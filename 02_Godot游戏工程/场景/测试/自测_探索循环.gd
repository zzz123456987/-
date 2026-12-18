extends Node
## 店铺到区域探索、换层、搜寻入库、隐藏层和返回的完整框架自测。

const 店铺场景 = preload("res://场景/玩法/店铺.tscn")

var _失败 := 0


func _ready() -> void:
	TimeState.当前天数 = 1
	TimeState.设置分钟(8 * 60)
	InventoryState.库存 = {}
	var 店铺: Control = 店铺场景.instantiate()
	add_child(店铺)
	await get_tree().process_frame
	店铺._应用营业状态(true)
	店铺.设置营业时长(1)
	TimeState.设置分钟(9 * 60)
	await get_tree().process_frame
	_断言(店铺._已到收摊时间, "营业到点后可以进入店外框架")
	店铺._打开外出()
	await get_tree().process_frame
	var 店外: Control = 店铺.店外页面
	_断言(店外.visible, "店铺可进入店外")
	_断言(店外.区域标题.text == "洞穴 · 浅层", "初始显示洞穴浅层")
	_断言(str(店外.背景.texture.resource_path).ends_with("洞穴-1.png"), "洞穴浅层显示正式背景")
	_断言(店外.get_node("区域选择/洞穴").disabled, "当前区域按钮不重复响应")
	_断言(店外.get_node("区域选择/垃圾场").disabled, "垃圾场素材未齐时不能进入")

	店外.搜寻.pressed.emit()
	_断言(InventoryState.数量("碎石") == 1, "第一次搜寻按浅层资源池获得碎石")
	_断言(TimeState.当前分钟 == 9 * 60 + 15, "搜寻一次推进15分钟")
	_断言(店外.本次收获.text.contains("碎石×1"), "本次收获显示已入库道具")
	店外.搜寻.pressed.emit()
	_断言(InventoryState.数量("小石子") == 1, "第二次搜寻轮换到下一件资源")
	_断言(TimeState.当前分钟 == 9 * 60 + 30, "再次搜寻继续累计行动时间")

	var 切换前分钟: int = TimeState.当前分钟
	店外.get_node("区域选择/高山").pressed.emit()
	_断言(店外.区域标题.text == "高山 · 山脚", "可切换到高山山脚")
	_断言(TimeState.当前分钟 == 切换前分钟, "切换区域不推进时间")
	店外.下一层.pressed.emit()
	_断言(店外.区域标题.text == "高山 · 山中", "下一层进入山中")
	店外.下一层.pressed.emit()
	_断言(店外.区域标题.text == "高山 · 山顶", "再次下一层进入山顶")
	_断言(店外.找隐藏.visible, "第3层显示隐藏入口按钮")
	店外.找隐藏.pressed.emit()
	_断言(店外.区域标题.text == "高山 · 隐藏层", "可进入高山隐藏层")
	_断言(str(店外.背景.texture.resource_path).ends_with("高山-隐藏.png"), "隐藏层显示对应正式背景")
	_断言(店外.搜寻.disabled, "隐藏层不分配道具时禁止搜寻")
	_断言(店外.下一层.disabled, "隐藏层不能继续向下一层")

	var 隐藏前库存 := InventoryState.库存.duplicate()
	var 隐藏前分钟: int = TimeState.当前分钟
	店外.搜寻一次()
	_断言(InventoryState.库存 == 隐藏前库存, "隐藏层搜寻不生成道具")
	_断言(TimeState.当前分钟 == 隐藏前分钟, "隐藏层无效搜寻不扣时间")
	店外.上一层.pressed.emit()
	_断言(店外.区域标题.text == "高山 · 山顶", "可从隐藏层返回第3层")
	_断言(not 店外.下一层.disabled, "已发现后第3层可再次进入隐藏层")
	店外.下一层.pressed.emit()
	_断言(店外.区域标题.text == "高山 · 隐藏层", "同一次外出可再次进入隐藏层")

	店外.get_node("返回").pressed.emit()
	await get_tree().process_frame
	_断言(not 店外.visible, "返回按钮回到店铺")
	_断言(InventoryState.数量("碎石") == 1 and InventoryState.数量("小石子") == 1, "返回店铺后搜寻成果保留")
	店铺._打开外出()
	_断言(店外.区域标题.text == "高山 · 山顶", "隐藏层离开后退回第3层")
	_断言(店外.找隐藏.visible, "再次外出后需要重新发现隐藏入口")
	_断言(店外.本次收获.text == "本次收获：无", "新的外出清空本次收获显示")

	if _失败 == 0:
		print("探索循环自测通过")
	else:
		push_error("探索循环自测失败：%d 项" % _失败)
	get_tree().quit(0 if _失败 == 0 else 1)


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("PASS  ", 说明)
	else:
		_失败 += 1
		push_error("FAIL  " + 说明)
