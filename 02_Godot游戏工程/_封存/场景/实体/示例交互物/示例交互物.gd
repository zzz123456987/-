extends Node2D
## L3 实体层 · 最小示例交互物
## 只拼装 + 实现交互契约：编号 / 被按键(键, 谁) / on_report(事件, 数据)。
## 换成自己游戏的东西时照这三条抄；实体里不放大段判断，判断归 L2。

signal 被互动(编号: StringName, 谁: Node)

@export var 编号: StringName = &""
@export var 互动优先级: int = 0
@export var 显示名: String = "示例交互物"


## 物件代理把清单里的这一行交给实体，只认自己关心的覆盖值
func 喂参数(行: Dictionary) -> void:
	if 行.has("互动优先级"):
		互动优先级 = int(行["互动优先级"])


func 被按键(键: StringName, 谁: Node) -> bool:
	if 键 != &"互动":
		return false
	print("[交互] %s（%s）被按下" % [显示名, 编号])
	被互动.emit(编号, 谁)
	return true


func on_report(事件: StringName, 数据: Variant = null) -> void:
	print("[上报] %s（%s）收到 %s：%s" % [显示名, 编号, 事件, str(数据)])
