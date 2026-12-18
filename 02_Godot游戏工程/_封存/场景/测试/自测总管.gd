extends Node2D
## 无头自测：编号账本 → 物件代理 → 交互转发 → 键盘归属。
## 跑法：godot --headless --path <工程根> res://场景/测试/自测总管.tscn

var _失败数 := 0
var _派给谁: Array = []


func _ready() -> void:
	Director.清空账本()
	var 代理 = preload("res://场景/物件代理/物件代理.gd").new()
	代理.list_path = "res://数据/测试/布局清单_测试图.gd"
	add_child(代理)

	_断言(Director.编号数() == 2, "测试图应登记 2 件，实际 %d 件" % Director.编号数())
	var 低优先 := Director.得到("T-01")
	var 高优先 := Director.得到("T-02")
	_断言(低优先 != null and 高优先 != null, "T-01 / T-02 应都能查到")
	if 低优先 == null or 高优先 == null:
		_收尾()
		return
	低优先.connect(&"被互动", _记一笔)
	高优先.connect(&"被互动", _记一笔)

	_断言(Director.交互(self, &"互动", [低优先]), "T-01 单独应能接键")
	_断言(_派给谁.size() == 1 and _派给谁[0] == &"T-01", "应只有 T-01 接到，实际 %s" % str(_派给谁))

	_派给谁.clear()
	_断言(Director.交互(self, &"互动", [低优先, 高优先]), "两件一起应能接键")
	_断言(_派给谁.size() == 1 and _派给谁[0] == &"T-02", "优先级高的 T-02 应先接，实际 %s" % str(_派给谁))

	var 甲 := Node.new()
	add_child(甲)
	_断言(Director.请求键盘(甲), "甲 应拿到键盘")
	_断言(not Director.请求键盘(self), "甲 占着键盘时别人抢不到")
	_派给谁.clear()
	_断言(not Director.交互(self, &"互动", [低优先]), "键盘被占用时交互应被拒")
	Director.释放键盘(甲)
	_断言(Director.交互(self, &"互动", [低优先]), "释放键盘后交互应恢复")
	_收尾()


func _记一笔(编号: StringName, _谁: Node) -> void:
	_派给谁.append(编号)


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("  [通过] %s" % 说明)
	else:
		_失败数 += 1
		push_error("  [失败] %s" % 说明)


func _收尾() -> void:
	if _失败数 == 0:
		print("自测通过：全部断言通过")
		get_tree().quit(0)
	else:
		push_error("自测失败：%d 项未通过" % _失败数)
		get_tree().quit(1)
