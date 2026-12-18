extends Node2D
## L4 场景层 · 物件代理
## 照一张布局清单，把这一局的东西建出来；换局只换这一层。
## 流程固定：按类型查场景表 → 实例化 → 先盖编号再挂进场景 → 喂参数 → 去总管登记。
## 红线：代理不许有默认清单，漏填清单路径直接报错（正式 / 测试必须显式分开）。

const 类型表 := {
	"示例交互物": "res://场景/实体/示例交互物/示例交互物.tscn",
}

## 注意：清单路径在检查器里叫 list_path（.tscn 只认 ASCII 属性名）
@export_file("*.gd") var list_path: String = ""


func _ready() -> void:
	if list_path.is_empty():
		push_error("物件代理：没填清单路径")
		return
	建造()


func 建造() -> void:
	var 脚本: Script = load(list_path)
	if 脚本 == null:
		push_error("物件代理：清单加载失败 %s" % list_path)
		return
	var 清单: Array = 脚本.get_script_constant_map().get("布局清单", [])
	for 行 in 清单:
		建一件(行)


func 建一件(行: Dictionary) -> Node:
	var 类型: String = 行.get("类型", "")
	if not 类型表.has(类型):
		push_error("物件代理：类型表里没有「%s」" % 类型)
		return null
	var 场景: PackedScene = load(类型表[类型])
	if 场景 == null:
		push_error("物件代理：场景加载失败 %s" % 类型表[类型])
		return null
	var 节点 = 场景.instantiate()
	# 先盖编号，再挂进场景：挂进去之后它就已经带着身份了
	节点.set("编号", StringName(行.get("编号", "")))
	add_child(节点)
	if 节点 is Node2D:
		节点.position = 行.get("位置", Vector2.ZERO) as Vector2
	# 喂参数：只把这一行的覆盖值交给它自己处理（契约方法，按名字调用）
	if 节点.has_method("喂参数"):
		节点.call("喂参数", 行)
	Director.登记(节点.get("编号"), 节点)
	return 节点
