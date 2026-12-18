class_name 拆解
## 共用拆解组件：按道具表里的配方消耗原物并生成其他物品。
## 不修改传入的库存；成功时通过返回字典里的「库存」给出新库存。


static func 执行(库存: Dictionary, 道具名: String, 道具表: Dictionary) -> Dictionary:
	if not 道具表.has(道具名):
		return _失败("道具不存在")
	var 道具: Dictionary = 道具表[道具名]
	var 配方: Dictionary = 道具.get("拆解", {})
	if 配方.is_empty():
		return _失败("这个道具不能拆解")

	var 消耗 := int(配方.get("消耗", 1))
	var 产出: Array = 配方.get("产出", [])
	if 消耗 <= 0 or 产出.is_empty():
		return _失败("拆解配方不完整")
	if int(库存.get(道具名, 0)) < 消耗:
		return _失败("道具数量不足")

	for 项 in 产出:
		var 产物名 := str(项.get("物品", ""))
		if not 道具表.has(产物名):
			return _失败("拆解产物不存在")
		if int(项.get("数量", 0)) <= 0:
			return _失败("拆解产物数量不合法")

	var 新库存 := 库存.duplicate(true)
	新库存[道具名] = int(新库存[道具名]) - 消耗
	for 项 in 产出:
		var 产物名 := str(项["物品"])
		新库存[产物名] = int(新库存.get(产物名, 0)) + int(项["数量"])
	return {"成功": true, "库存": 新库存}


static func _失败(原因: String) -> Dictionary:
	return {"成功": false, "原因": 原因}
