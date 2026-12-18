extends Node
## L5 流程层 · 场景总管（autoload 名：Director）
## 全工程唯一的一本账：编号 → 节点。只登记、只转发、自己不做判断。
## 交互物契约只有三条：编号、被按键(键, 谁)、on_report(事件, 数据)。
## 红线：本文件不许出现任何具体游戏名词（门、箱子、玩家都不该出现在这里）。

var _账本: Dictionary = {}
var _键盘占用者: Node = null


# ---------- 编号账本 ----------

func 登记(编号: StringName, 节点: Node) -> void:
	if 编号 == &"":
		push_error("场景总管：编号为空，拒绝登记")
		return
	if 节点 == null or not is_instance_valid(节点):
		push_error("场景总管：节点无效，拒绝登记")
		return
	var 旧节点 = _账本.get(编号)
	if 旧节点 != null and is_instance_valid(旧节点) and 旧节点 != 节点:
		push_error("场景总管：编号重复「%s」，后登记的被拒绝" % 编号)
		return
	_账本[编号] = 节点
	节点.tree_exiting.connect(注销.bind(编号), CONNECT_ONE_SHOT)


func 注销(编号: StringName) -> void:
	_账本.erase(编号)


func 得到(编号: StringName) -> Node:
	var 节点 = _账本.get(编号)
	if 节点 == null or not is_instance_valid(节点):
		return null
	return 节点


func 编号数() -> int:
	return _账本.size()


func 清空账本() -> void:
	_账本.clear()
	_键盘占用者 = null


# ---------- 交互转发 ----------

## 谁按了键，只上报感应区；总管把话递给第一件认下这个键的东西。
## 返回 true = 有人接了这个键。
func 交互(谁: Node, 键: StringName, 感应区们: Array) -> bool:
	if _键盘占用者 != null and is_instance_valid(_键盘占用者) and _键盘占用者 != 谁:
		return false
	for 节点 in _收集候选(感应区们):
		if not 节点.has_method("被按键"):
			continue
		if 节点.被按键(键, 谁):
			return true
	return false


func _收集候选(感应区们: Array) -> Array:
	var 候选: Array = []
	var 已见: Dictionary = {}
	for 区 in 感应区们:
		if 区 == null or not is_instance_valid(区):
			continue
		var 起点们: Array = []
		if 区 is Area2D:
			起点们.append_array(区.get_overlapping_bodies())
			起点们.append_array(区.get_overlapping_areas())
		else:
			起点们.append(区)
		for 起点 in 起点们:
			var 编号节点 := _向上找编号(起点)
			if 编号节点 == null:
				continue
			var 编号 = 编号节点.get("编号")
			if 编号 == null or 编号 == &"" or 已见.has(编号):
				continue
			已见[编号] = true
			候选.append(编号节点)
	候选.sort_custom(_优先级更高)
	return 候选


func _向上找编号(节点: Node) -> Node:
	var 当前 := 节点
	while 当前 != null:
		var 编号 = 当前.get("编号")
		if 编号 != null and 编号 != &"":
			return 当前
		当前 = 当前.get_parent()
	return null


func _优先级更高(甲: Node, 乙: Node) -> bool:
	return _取优先级(甲) > _取优先级(乙)


func _取优先级(节点: Node) -> int:
	var 值 = 节点.get("互动优先级")
	if 值 == null:
		return 0
	return int(值)


# ---------- 键盘归属（同一时刻只许一个人吃键盘） ----------

func 请求键盘(谁: Node) -> bool:
	if 谁 == null:
		return false
	if _键盘占用者 != null and is_instance_valid(_键盘占用者) and _键盘占用者 != 谁:
		return false
	_键盘占用者 = 谁
	return true


func 释放键盘(谁: Node) -> void:
	if _键盘占用者 == 谁:
		_键盘占用者 = null


func 键盘被谁占用() -> Node:
	if _键盘占用者 != null and not is_instance_valid(_键盘占用者):
		_键盘占用者 = null
	return _键盘占用者
