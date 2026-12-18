extends Control
## 店外框架：区域切换、普通层搜寻入库、隐藏层入口、返回店铺，以及 NPC 任意边缘离场。
## 搜寻暂按资源池顺序轮换，便于直接检查分配；正式概率与泥坑数值后续接入。

signal NPC离场(编号: String, 方向: String)

const 区域数据 = preload("res://数据/探索区域表.gd")
const 地图尺寸 := Vector2(2560, 1080)

@onready var 背景: TextureRect = $背景
@onready var 区域标题: Label = $区域标题
@onready var 结果: Label = $结果
@onready var 本次收获: Label = $本次收获
@onready var 上一层: Button = $层操作/上一层
@onready var 下一层: Button = $层操作/下一层
@onready var 搜寻: Button = $层操作/搜寻
@onready var 找隐藏: Button = $层操作/找隐藏

var _当前区域 := "洞穴"
var _当前层 := 0
var _隐藏已发现 := false
var _搜寻游标: Dictionary = {}
var _收获内容: Dictionary = {}
var _NPC位置: Dictionary = {}
var _已离开NPC: Dictionary = {}


func _ready() -> void:
	$返回.pressed.connect(_返回店铺)
	for 区域名 in ["洞穴", "高山", "海洋", "垃圾场"]:
		$区域选择.get_node(区域名).pressed.connect(选择区域.bind(区域名))
	上一层.pressed.connect(换层.bind(-1))
	下一层.pressed.connect(换层.bind(1))
	搜寻.pressed.connect(搜寻一次)
	找隐藏.pressed.connect(寻找隐藏入口)
	_刷新探索()


func 打开() -> void:
	visible = true
	# 离开区域后，上一次发现的隐藏入口失效；若当时位于隐藏层，先退回第3层。
	if _当前层 == 3:
		_当前层 = 2
	_隐藏已发现 = false
	_收获内容.clear()
	结果.text = ""
	_刷新探索()


func _返回店铺() -> void:
	get_parent()._关闭外出()


func 选择区域(区域名: String) -> void:
	var 区域: Dictionary = 区域数据.区域表.get(区域名, {})
	if 区域.is_empty() or not 区域.get("就绪", false):
		结果.text = "这个区域的素材还没接好"
		return
	_当前区域 = 区域名
	_当前层 = 0
	_隐藏已发现 = false
	结果.text = ""
	_刷新探索()


func 换层(方向: int) -> void:
	if _当前层 == 3:
		if 方向 < 0:
			_当前层 = 2
			结果.text = "返回第3层"
			_刷新探索()
		return
	if _当前层 == 2 and 方向 > 0 and _隐藏已发现:
		_当前层 = 3
		结果.text = "进入已发现的隐藏层"
		_刷新探索()
		return
	var 新层 := clampi(_当前层 + 方向, 0, 2)
	if 新层 == _当前层:
		结果.text = "已经在这一侧尽头"
		return
	_当前层 = 新层
	结果.text = ""
	_刷新探索()


func 寻找隐藏入口() -> void:
	# 框架阶段先保证入口流程可玩；概率发现判定后续替换这里。
	if _当前层 != 2:
		return
	_隐藏已发现 = true
	_当前层 = 3
	结果.text = "发现隐藏入口；本层当前不放道具"
	_刷新探索()


func 搜寻一次() -> void:
	if _当前层 == 3:
		结果.text = "隐藏层当前不放道具"
		return
	var 层 := _当前层数据()
	var 资源: Array = 层.get("资源", [])
	if 资源.is_empty():
		结果.text = "这一层没有可搜寻内容"
		return
	var 键 := "%s|%d" % [_当前区域, _当前层]
	var 序号 := int(_搜寻游标.get(键, 0))
	var 道具名 := str(资源[序号 % 资源.size()])
	_搜寻游标[键] = 序号 + 1
	InventoryState.添加(道具名)
	_收获内容[道具名] = int(_收获内容.get(道具名, 0)) + 1
	结果.text = "获得：%s ×1" % 道具名
	var 店铺 := get_parent()
	if 店铺.has_method("完成行动"):
		店铺.完成行动()
	_刷新收获()


func _当前层数据() -> Dictionary:
	var 区域: Dictionary = 区域数据.区域表[_当前区域]
	return 区域["层级"][_当前层]


func _刷新探索() -> void:
	var 层 := _当前层数据()
	背景.texture = load(str(层["贴图"])) if not str(层["贴图"]).is_empty() else null
	区域标题.text = "%s · %s" % [_当前区域, str(层["名字"])]
	上一层.disabled = _当前层 == 0
	下一层.disabled = _当前层 == 3 or (_当前层 == 2 and not _隐藏已发现)
	搜寻.disabled = _当前层 == 3
	找隐藏.visible = _当前层 == 2 and not _隐藏已发现
	for 区域名 in ["洞穴", "高山", "海洋", "垃圾场"]:
		var 按钮: Button = $区域选择.get_node(区域名)
		var 就绪: bool = 区域数据.区域表[区域名].get("就绪", false)
		按钮.disabled = not 就绪 or 区域名 == _当前区域
	_刷新收获()


func _刷新收获() -> void:
	if _收获内容.is_empty():
		本次收获.text = "本次收获：无"
		return
	var 片段: PackedStringArray = []
	for 道具名 in _收获内容:
		片段.append("%s×%d" % [道具名, int(_收获内容[道具名])])
	本次收获.text = "本次收获：" + "、".join(片段)


func 登记NPC(编号: String, 位置: Vector2) -> bool:
	if not _编号有效(编号):
		return false
	# 重新登记用于新的一天或重新入场，清除上一次离场记录。
	_NPC位置[编号] = 位置
	_已离开NPC.erase(编号)
	return true


func 移动NPC(编号: String, 位置: Vector2) -> bool:
	if not _NPC位置.has(编号) or _已离开NPC.has(编号):
		return false
	_NPC位置[编号] = 位置
	var 方向 := _离场方向(位置)
	if 方向.is_empty():
		return false
	_已离开NPC[编号] = 方向
	NPC离场.emit(编号, 方向)
	return true


func NPC已离开(编号: String) -> bool:
	return _已离开NPC.has(编号)


func 获取NPC离场方向(编号: String) -> String:
	return str(_已离开NPC.get(编号, ""))


func _离场方向(位置: Vector2) -> String:
	# 地图边上的点仍算图内；真正越过任意一条边才记离场。
	if 位置.x < 0.0:
		return "左"
	if 位置.x > 地图尺寸.x:
		return "右"
	if 位置.y < 0.0:
		return "上"
	if 位置.y > 地图尺寸.y:
		return "下"
	return ""


func _编号有效(编号: String) -> bool:
	if 编号.is_empty():
		return false
	for 字节 in 编号.to_utf8_buffer():
		if 字节 == 0 or 字节 > 127:
			return false
	return true
