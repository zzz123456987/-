extends Node
## 店铺内账本接口、模态输入与保存的无头自测。

const 店铺场景 = preload("res://场景/玩法/店铺.tscn")
const 测试存档 := "res://.godot/ledger_shop_selftest_ascii.dat"

var _失败 := 0


func _ready() -> void:
	_清理存档()
	TimeState.当前天数 = 1
	TimeState.设置分钟(8 * 60)
	var 店铺: Control = 店铺场景.instantiate()
	add_child(店铺)
	店铺.账本页面.存档路径 = 测试存档
	await get_tree().process_frame
	店铺._应用营业状态(true)
	var 行动前 := TimeState.当前分钟

	店铺.打开账本()
	var 账本: Control = 店铺.账本页面
	_检查(账本.visible, "店铺公开接口可以打开账本")
	_检查(TimeState.当前分钟 == 行动前, "打开账本不推进时间")
	_检查(账本.z_index > 店铺.等客遮罩.z_index and 账本.z_index < 店铺.get_node("时间过渡遮罩").z_index, "账本位于等客菜单之上、时间过渡之下")

	店铺._打开等客菜单()
	店铺._打开背包()
	店铺._打开箱子背包()
	店铺._打开合成页()
	店铺._打开外出()
	店铺._打开睡觉面板()
	店铺._打开暂停()
	店铺._切换营业()
	店铺._开始拖拽(Vector2(180, 222))
	_检查(not 店铺.等客遮罩.visible and not 店铺.背包面板.visible and not 店铺.箱子背包面板.visible, "账本阻断等客菜单、背包和箱子")
	_检查(not 店铺.合成页面.visible and not 店铺.店外页面.visible and not 店铺.睡觉面板.visible, "账本阻断合成、外出和睡觉")
	_检查(not 店铺.暂停遮罩.visible and 店铺._营业中 and 店铺._拖拽道具 == null, "账本阻断暂停、门切换与拖放")

	账本.开始绘制(Vector2(11, 9))
	账本.结束绘制()
	账本.关闭()
	_检查(not 账本.visible and TimeState.当前分钟 == 行动前, "绘制和关闭账本都不推进时间")
	店铺.打开账本()
	_检查(账本.visible and 账本._页面[0].get_pixel(11, 9) == Color.BLACK, "店铺内关闭重开恢复已保存像素")

	账本.关闭()
	店铺._打开等客菜单()
	_检查(店铺.等客遮罩.visible, "账本关闭后等客菜单恢复可用")
	店铺.打开账本()
	_检查(not 账本.visible, "等客菜单打开时不能打开账本")
	店铺._取消等待()
	店铺.打开账本()
	_检查(账本.visible, "取消等客后账本恢复可用")
	账本.关闭()
	店铺._打开背包()
	_检查(店铺.背包面板.visible, "账本关闭后底层操作恢复")
	店铺._隐藏背包()

	店铺.queue_free()
	await get_tree().process_frame
	_清理存档()
	print("RESULT  ", "店铺账本自测全部通过" if _失败 == 0 else "%d 项失败" % _失败)
	get_tree().quit(0 if _失败 == 0 else 1)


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
