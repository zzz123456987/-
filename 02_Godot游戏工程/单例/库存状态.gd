extends Node
## L3 全局库存状态。autoload 名必须使用 ASCII：InventoryState。

signal 库存变化

# 测试开局：三种基础道具各 1 个
var 库存 := {
	"木料": 1,
	"金属": 1,
	"布料": 1,
}


func 数量(道具: String) -> int:
	return int(库存.get(道具, 0))


func 添加(道具: String, 数量值: int = 1) -> void:
	库存[道具] = 数量(道具) + 数量值
	库存变化.emit()


func 移除(道具: String, 数量值: int = 1) -> bool:
	var 现有 := 数量(道具)
	if 现有 < 数量值:
		return false
	库存[道具] = 现有 - 数量值
	库存变化.emit()
	return true
