extends Control
## 店铺页：门外背景与室内色调跟随 TimeState；开门、门内等待、来客、营业时间到、暂停。

signal 等待中断(原因: String, 数据: Variant)

const 时间数据 = preload("res://数据/时间表.gd")
const 来客计划组件 = preload("res://组件/每日来客计划.gd")
const 默认营业时长小时 := 12
const 客人离场等待帧数 := 150
const 背包打开Y := 268.0
const 背包收起Y := 350.0
const 背包收起偏移 := -4.0
const 背包滑动时长 := 0.15
const 时段过渡秒 := 0.5

# 人物素材暂不接入，等玩家自己处理后再提供正式清单。
const NPC立绘路径 := []

@onready var _门外节点 := {
	"早上": $门外_早上,
	"中午": $门外_中午,
	"下午": $门外_下午,
	"晚上": $门外_晚上,
}

@onready var _室内节点: Array[CanvasItem] = [
	$主场景_开门,
	$主场景_闭门,
	$客人框,
	$桌子_最上层,
	$装饰层,
	$家具_箱子,
	$家具_架子,
	$家具_架子_前,
]
## 桌面与架子上的道具图层；放进这些容器的道具会随室内色调一起变化。
var _道具图层: Array[CanvasItem] = []

@onready var 装饰层: Control = $装饰层
@onready var 客人框: Control = $客人框
@onready var 立绘: TextureRect = $客人框/立绘
@onready var 客人点击: Button = $客人点击
@onready var 门点击: Button = $门点击
@onready var 需求气泡: Panel = $需求气泡
@onready var 开门场景: TextureRect = $主场景_开门
@onready var 闭门场景: TextureRect = $主场景_闭门
@onready var 暂停遮罩: Control = $暂停遮罩
@onready var 拉手: Button = $拉手
@onready var 背包面板: TextureRect = $背包面板
@onready var 背包收起: Button = $背包收起
@onready var 箱子背包面板: TextureRect = $箱子背包面板
@onready var 合成页面: Control = $合成页面
@onready var 外出箭头: TextureRect = $外出箭头
@onready var 外出点击: Button = $外出点击
@onready var 店外页面: Control = $店外页面
@onready var 睡觉面板: Control = $睡觉面板
@onready var 等客遮罩: Control = $等客遮罩
@onready var 等客菜单: Panel = $等客遮罩/等客菜单
@onready var 账本页面: Control = $账本页面

var _营业中 := false
var 营业时长小时 := 默认营业时长小时
var 行动耗时分钟 := 15
var 来客计划: 来客计划组件 = 来客计划组件.new()
## 特殊事件回调接收（当前天数, 当前分钟），返回非 null 数据时立即中断等待。
var 特殊事件检查: Callable = Callable()
var _上次分钟 := 0
var _已经过分钟 := 0
var _已到收摊时间 := false
var _等待中 := false
var _背包补间: Tween
var _时段补间: Tween
var _显示时段 := ""
var _客人序号 := 0
var _睡觉分钟 := 8 * 60
var _睡觉中 := false


func _ready() -> void:
	# 立绘只等比例缩放，任何情况下都不许拉长或压窄
	立绘.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	立绘.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	TimeState.时间变化.connect(_时间变化)
	_上次分钟 = TimeState.当前分钟
	_显示时段 = TimeState.当前时段()
	_刷新门外()
	门点击.pressed.connect(_切换营业)
	客人点击.pressed.connect(_来客人)  # 测试期：点客人换下一位，正式需求逻辑接入后改
	拉手.pressed.connect(_打开背包)
	背包收起.pressed.connect(_收起背包)
	$箱子/点击.pressed.connect(_打开箱子背包)
	$箱子背包面板/关闭.pressed.connect(_关闭箱子背包)
	$合成点击.pressed.connect(_打开合成页)
	外出点击.pressed.connect(_打开外出)
	$睡觉点击.pressed.connect(_打开睡觉面板)
	$睡觉面板/睡觉时间图/开门输入.text_changed.connect(_营业时间输入变化.bind($睡觉面板/睡觉时间图/开门输入))
	$睡觉面板/睡觉时间图/打烊输入.text_changed.connect(_营业时间输入变化.bind($睡觉面板/睡觉时间图/打烊输入))
	$睡觉面板/睡觉时间图/确认.pressed.connect(_确认睡觉)
	$睡觉面板/睡觉时间图/取消.pressed.connect(_关闭睡觉面板)
	$暂停按钮.pressed.connect(_打开暂停)
	$暂停遮罩/主菜单/继续游戏.pressed.connect(_关闭暂停)
	$暂停遮罩/主菜单/游戏设置.pressed.connect(_打开游戏设置)
	$暂停遮罩/主菜单/操作说明.pressed.connect(_打开操作说明)
	$暂停遮罩/主菜单/退出游戏.pressed.connect(_退出游戏)
	$暂停遮罩/设置页/返回.pressed.connect(_返回暂停主菜单)
	$暂停遮罩/操作页/返回.pressed.connect(_返回暂停主菜单)
	$暂停遮罩/设置页/可视.toggled.connect(_切换可视)
	等客菜单.get_node("等15分钟").pressed.connect(_开始等待.bind(15))
	等客菜单.get_node("等1小时").pressed.connect(_开始等待.bind(60))
	等客菜单.get_node("提前关门").pressed.connect(_提前关门)
	$等客遮罩/压暗.gui_input.connect(_等客遮罩输入)
	_初始化拖拽()
	_应用营业状态(false)


func _exit_tree() -> void:
	if TimeState.时间变化.is_connected(_时间变化):
		TimeState.时间变化.disconnect(_时间变化)


func _刷新门外() -> void:
	var 时段 := TimeState.当前时段()
	for 名字 in _门外节点:
		_门外节点[名字].visible = 名字 == 时段
	var 色调: Color = 时间数据.室内色调表[时段]
	for 节点 in _室内节点:
		节点.modulate = 色调
	for 节点 in _道具图层:
		节点.modulate = 色调


func _时间变化(当前分钟: int) -> void:
	if _睡觉中:
		_上次分钟 = 当前分钟
		return
	var 新时段 := TimeState.当前时段()
	if 新时段 != _显示时段:
		_过渡时段(新时段)
	if not _营业中 or _已到收摊时间:
		_上次分钟 = 当前分钟
		return
	_已经过分钟 += posmod(当前分钟 - _上次分钟, 24 * 60)
	_上次分钟 = 当前分钟
	if _已经过分钟 >= 营业时长小时 * 60:
		_收摊时间到()


func _过渡时段(新时段: String) -> void:
	_显示时段 = 新时段
	if _时段补间 and _时段补间.is_valid():
		_时段补间.kill()
	var 遮罩: ColorRect = $时间过渡遮罩
	遮罩.visible = true
	_时段补间 = create_tween()
	_时段补间.tween_property(遮罩, "color:a", 1.0, 时段过渡秒).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	_时段补间.tween_callback(_刷新门外)
	_时段补间.tween_property(遮罩, "color:a", 0.0, 时段过渡秒).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	_时段补间.tween_callback(_结束时段过渡)


func _结束时段过渡() -> void:
	$时间过渡遮罩.visible = false


func 设置营业时长(小时: int) -> void:
	营业时长小时 = clampi(小时, 1, 24)


func _切换营业() -> void:
	if _操作被等待阻断():
		return
	if not _营业中:
		_应用营业状态(true)
	elif _已到收摊时间:
		_应用营业状态(false)
	else:
		_打开等客菜单()


func 摆出家具(名字: String, 显示: bool = true) -> void:
	# 只有家具从未安装变成已安装才计一次行动，移动道具不计时。
	var 节点 := get_node_or_null("家具_" + 名字)
	var 本次安装 := false
	if 节点:
		本次安装 = 显示 and not 节点.visible
		节点.visible = 显示
	# 有前遮挡层的家具（如架子框架）一起显隐
	var 前层 := get_node_or_null("家具_" + 名字 + "_前")
	if 前层:
		前层.visible = 显示
	if 本次安装:
		完成行动()


func _应用营业状态(开: bool) -> void:
	_营业中 = 开
	if 开:
		# 提前关门后重开只重新计时，保留当天已经营时长和来客计划。
		_上次分钟 = TimeState.当前分钟
	开门场景.visible = 开
	闭门场景.visible = not 开
	装饰层.visible = not 开
	客人框.visible = false
	客人点击.visible = false
	客人点击.disabled = true
	门点击.disabled = false
	需求气泡.visible = false
	if 开:
		_来客人()
	_刷新外出箭头()


func _暂停中() -> bool:
	# 暂停菜单打开时，店铺与合成页的点击、拖放和行动扣时全部让位；
	# 菜单自身的按钮不经过本守卫，因此仍可继续操作。
	return 暂停遮罩.visible


func _操作被等待阻断() -> bool:
	return _等待中 or 等客遮罩.visible or 账本页面.visible or _暂停中()


func _打开等客菜单() -> void:
	if _操作被等待阻断() or not _营业中 or _已到收摊时间:
		return
	等客菜单.visible = true
	等客遮罩.visible = true


func _结束等待界面() -> void:
	_等待中 = false
	等客遮罩.visible = false
	等客菜单.visible = true


func _等客遮罩输入(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and event.pressed:
		if not _等待中:
			_取消等待()
		$等客遮罩/压暗.accept_event()


func _取消等待() -> void:
	if not _等待中:
		_结束等待界面()


func _提前关门() -> void:
	if _等待中:
		return
	_结束等待界面()
	_应用营业状态(false)


func _开始等待(分钟: int) -> void:
	if not _营业中 or _已到收摊时间 or _等待中:
		return
	var 剩余分钟 := maxi(0, 营业时长小时 * 60 - _已经过分钟)
	var 等待分钟 := mini(maxi(0, 分钟), 剩余分钟)
	等客菜单.visible = false
	等客遮罩.visible = true
	_等待中 = true
	# 同步推进游戏分钟；事件和收摊判断均不等待现实帧或定时器。
	for _i in 等待分钟:
		TimeState.推进分钟(1)
		var 到期id们: Array = []
		if 来客计划 != null:
			for 来客 in 来客计划.查询到期(TimeState.当前天数, TimeState.当前分钟):
				到期id们.append(str(来客["id"]))
		if not 到期id们.is_empty():
			_结束等待界面()
			等待中断.emit("来客", 到期id们)
			return
		if 特殊事件检查.is_valid():
			var 事件数据: Variant = 特殊事件检查.call(TimeState.当前天数, TimeState.当前分钟)
			if 事件数据 != null:
				_结束等待界面()
				等待中断.emit("特殊事件", 事件数据)
				return
		if _已到收摊时间:
			_结束等待界面()
			等待中断.emit("营业结束", {})
			return
	_结束等待界面()


func _来客人() -> void:
	if not _营业中 or _已到收摊时间:
		return
	if NPC立绘路径.is_empty():
		客人框.visible = false
		客人点击.visible = false
		客人点击.disabled = true
		需求气泡.visible = false
		return
	var 图: Texture2D = load(NPC立绘路径[_客人序号 % NPC立绘路径.size()])
	_客人序号 += 1
	# 原图原样放入，底边统一对齐 340，水平居中
	立绘.texture = 图
	立绘.size = 图.get_size()
	立绘.position = Vector2((192.0 - 立绘.size.x) / 2.0, 340.0 - 立绘.size.y - 客人框.position.y)
	立绘.visible = true
	需求气泡.get_node("文字").text = "……"
	客人框.visible = true
	客人点击.visible = true
	客人点击.disabled = false
	需求气泡.visible = true


func _收摊时间到() -> void:
	_已到收摊时间 = true
	门点击.disabled = false
	_刷新外出箭头()
	if not 客人框.visible:
		return
	需求气泡.get_node("文字").text = "今天先到这里，我该走了。"
	for _i in 客人离场等待帧数:
		await get_tree().process_frame
	_客人离场()


func _客人离场() -> void:
	if not 客人框.visible:
		return
	客人框.visible = false
	客人点击.visible = false
	客人点击.disabled = true
	需求气泡.visible = false


func _刷新外出箭头() -> void:
	var 显示 := _营业中 and _已到收摊时间 and not 店外页面.visible
	外出箭头.visible = 显示
	外出点击.visible = 显示
	外出点击.disabled = not 显示


func _打开外出() -> void:
	if _操作被等待阻断():
		return
	if not _营业中 or not _已到收摊时间:
		return
	_隐藏背包()
	_关闭箱子背包()
	if 合成页面.visible:
		合成页面.关闭()
	店外页面.打开()
	_刷新外出箭头()


func _关闭外出() -> void:
	店外页面.visible = false
	_刷新外出箭头()


func _打开睡觉面板() -> void:
	if _操作被等待阻断():
		return
	if 店外页面.visible:
		return
	if _时段补间 and _时段补间.is_running():
		return
	_隐藏背包()
	_关闭箱子背包()
	if 合成页面.visible:
		合成页面.关闭()
	$睡觉面板/睡觉时间图/开门输入.clear()
	$睡觉面板/睡觉时间图/打烊输入.clear()
	_刷新睡觉确认()
	睡觉面板.visible = true


func _关闭睡觉面板() -> void:
	睡觉面板.visible = false


func _营业时间输入变化(新文本: String, 编辑: LineEdit) -> void:
	var 纯数字 := ""
	for 字符 in 新文本:
		if 字符 in "0123456789" and 纯数字.length() < 2:
			纯数字 += 字符
	if 新文本 != 纯数字:
		编辑.text = 纯数字
		编辑.caret_column = 纯数字.length()
	_刷新睡觉确认()


func _小时有效(编辑: LineEdit) -> bool:
	var 文本 := 编辑.text.strip_edges()
	if 文本.is_empty() or not 文本.is_valid_int():
		return false
	var 小时 := 文本.to_int()
	return 小时 >= 0 and 小时 <= 23


func _营业时间有效() -> bool:
	var 开门输入: LineEdit = $睡觉面板/睡觉时间图/开门输入
	var 打烊输入: LineEdit = $睡觉面板/睡觉时间图/打烊输入
	return _小时有效(开门输入) and _小时有效(打烊输入) and 开门输入.text.to_int() != 打烊输入.text.to_int()


func _刷新睡觉确认() -> void:
	$睡觉面板/睡觉时间图/确认.disabled = not _营业时间有效()


func _确认睡觉() -> void:
	if _操作被等待阻断() or not _营业时间有效():
		return
	if _时段补间 and _时段补间.is_running():
		return
	var 开门分钟: int = $睡觉面板/睡觉时间图/开门输入.text.to_int() * 60
	var 打烊分钟: int = $睡觉面板/睡觉时间图/打烊输入.text.to_int() * 60
	# 睡到下一次开门；可精确到分钟，不要求玩家另填睡觉时长。
	_睡觉分钟 = posmod(开门分钟 - TimeState.当前分钟 - 1, 24 * 60) + 1
	营业时长小时 = int(posmod(打烊分钟 - 开门分钟, 24 * 60) / 60)
	_关闭睡觉面板()
	_应用营业状态(false)
	var 遮罩: ColorRect = $时间过渡遮罩
	遮罩.visible = true
	_时段补间 = create_tween()
	_时段补间.tween_property(遮罩, "color:a", 1.0, 时段过渡秒).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	_时段补间.tween_callback(_完成睡觉)
	_时段补间.tween_property(遮罩, "color:a", 0.0, 时段过渡秒).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	_时段补间.tween_callback(_结束时段过渡)


func _完成睡觉() -> void:
	_睡觉中 = true
	TimeState.推进分钟(_睡觉分钟)
	_睡觉中 = false
	_显示时段 = TimeState.当前时段()
	_刷新门外()
	_已到收摊时间 = false
	_已经过分钟 = 0
	_上次分钟 = TimeState.当前分钟
	_刷新外出箭头()


func _打开背包() -> void:
	if _操作被等待阻断():
		return
	if _背包补间 and _背包补间.is_valid():
		_背包补间.kill()
	if not 背包面板.visible:
		背包面板.position.y = 背包收起Y
		背包收起.position.y = 背包收起Y + 背包收起偏移
		背包面板.visible = true
		背包收起.visible = true
	_背包补间 = create_tween().set_parallel(true)
	_背包补间.tween_property(背包面板, "position:y", 背包打开Y, 背包滑动时长).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	_背包补间.tween_property(背包收起, "position:y", 背包打开Y + 背包收起偏移, 背包滑动时长).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)


func _收起背包() -> void:
	if _操作被等待阻断():
		return
	if not 背包面板.visible:
		return
	if _背包补间 and _背包补间.is_valid():
		_背包补间.kill()
	_背包补间 = create_tween().set_parallel(true)
	_背包补间.tween_property(背包面板, "position:y", 背包收起Y, 背包滑动时长).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	_背包补间.tween_property(背包收起, "position:y", 背包收起Y + 背包收起偏移, 背包滑动时长).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	_背包补间.chain().tween_callback(_隐藏背包)


func _隐藏背包() -> void:
	背包面板.visible = false
	背包收起.visible = false


func _打开箱子背包() -> void:
	if _操作被等待阻断():
		return
	箱子背包面板.visible = true


func _关闭箱子背包() -> void:
	if _操作被等待阻断():
		return
	箱子背包面板.visible = false


func 打开账本() -> void:
	# 正式桌面账本素材未提供前，由此接口供自测和后续道具调用，不放假书。
	if _操作被等待阻断() or 店外页面.visible or 睡觉面板.visible or 暂停遮罩.visible:
		return
	if _时段补间 and _时段补间.is_running():
		return
	_隐藏背包()
	_关闭箱子背包()
	if 合成页面.visible:
		合成页面.关闭()
	账本页面.打开()


func _打开合成页() -> void:
	if _操作被等待阻断():
		return
	if _背包补间 and _背包补间.is_valid():
		_背包补间.kill()
	_隐藏背包()
	_关闭箱子背包()
	合成页面.打开()


func _打开暂停() -> void:
	if _操作被等待阻断():
		return
	暂停遮罩.visible = true
	_返回暂停主菜单()


func _关闭暂停() -> void:
	暂停遮罩.visible = false
	_返回暂停主菜单()


func _打开游戏设置() -> void:
	$暂停遮罩/主菜单.visible = false
	$暂停遮罩/操作页.visible = false
	$暂停遮罩/设置页.visible = true


func _打开操作说明() -> void:
	$暂停遮罩/主菜单.visible = false
	$暂停遮罩/设置页.visible = false
	$暂停遮罩/操作页.visible = true


func _返回暂停主菜单() -> void:
	$暂停遮罩/主菜单.visible = true
	$暂停遮罩/设置页.visible = false
	$暂停遮罩/操作页.visible = false


func _退出游戏() -> void:
	get_tree().quit()


func _切换可视(开启: bool) -> void:
	$可视区域.visible = 开启
	合成页面.设置可视(开启)
	$暂停遮罩/设置页/可视.text = "可视：开" if 开启 else "可视：关"


## —— 背包拖拽与格子高光 ——
## 背包内按 20×20 一个格子，平时不显示网格；拖道具到背包上时，
## 按道具实际大小算出占几格，对应格子亮白色高光预览。
const 格子边长 := 20.0
const 网格原点 := Vector2(2, 12)
const 网格列 := 12
const 网格行 := 4

## 箱子背包：原图内部 320×240，按 20×20 共 16 列 × 12 排。
## 右上第 16 列第 1 排被叉挡住，永不接收道具。
const 箱子网格原点 := Vector2(2, 24)
const 箱子网格列 := 16
const 箱子网格行 := 12
const 箱子禁用格 := Vector2i(15, 0)

var _箱子已放容器: Control
var _箱子高光容器: Control
var _拖拽箱子格 := Vector2i(-1, -1)

var _拖拽层: Control
var _已放容器: Control
var _高光容器: Control
var _测试道具容器: Control
var _拖拽道具: ColorRect
var _拖拽原父: Node
var _拖拽原位 := Vector2.ZERO
var _拖拽可放 := false
var _拖拽格列 := Vector2i.ZERO

## —— 交易区：概念图 12 列 × 2 排，前排遮挡后排 ——
## 高度不占格，只按宽度占列；底边对齐目标排格子底边。
const 交易格边 := 20.0
const 交易排原点 := [Vector2(155, 217), Vector2(134, 239)]
const 交易列数 := 12

var _交易高光容器: Control
var _交易已放容器: Control
var _交易格: Array[Control] = []
var _交易占用 := {}

## —— 道具2：左右各 4 列 × 2 排，只收特定标注道具 ——
## 左组两排分开，右组两排无间隔；前排遮挡后排，所有道具只占底边所在格。
const 道具2格边 := 20.0
const 道具2排原点 := [Vector2(461, 219), Vector2(555, 220), Vector2(441, 241), Vector2(555, 240)]
const 道具2列数 := 4

var _道具2格层: Control
var _道具2高光容器: Control
var _道具2格: Array[Control] = []
var _道具2占用 := {}

## —— 抽屉：两个独立位置，只收特定标注道具 ——
## 不看宽高，每格一件，底边对齐；已有道具时新道具原路返回。
const 抽屉格尺寸 := Vector2(34, 9)
const 抽屉格位置 := [Vector2(456, 324), Vector2(576, 324)]

var _抽屉格层: Control
var _抽屉高光容器: Control
var _抽屉格: Array[Control] = []
var _拖拽抽屉格 := -1

var _拖拽目标区域 := ""
var _拖拽目标格: Array[int] = []
var _拖拽锚格 := -1
var _拖拽原区域 := ""
var _拖拽原格: Array[int] = []

## —— 墙面画位：概念图-2，左片 7列6排、右片 7列3排 ——
## 只收标注 allow_art 的画，其它道具放不上；宽度占列、底边对齐，规则同交易区。
const 画位格边 := 20.0
const 画位列数 := 7

var _画位排原点: Array[Vector2] = []
var _画位格: Array[Control] = []
var _画位占用 := {}
var _画位格层: Control
var _画位高光容器: Control

## —— 架子摆放位：按 格子/架子.png 的连通块 ——
## 连起来的格子算一整块，不连的是独立位；不用点击，直接拖上去，
## 每块只放一件，底边对齐块底、水平居中，规则同抽屉。
## 高度：顶排（前 3 块）最多两格高，其余排只放一格高。
## 底排（三连通大格）只收标注 allow_shelf_bottom 的特定道具。
## 层级：浅色框架和描边属前遮挡层，盖住摆进去的道具；背板只当背景。
const 架位原点 := Vector2(470, 109)
const 架位块 := [
	Rect2(0, 0, 20, 20), Rect2(24, 0, 20, 20), Rect2(48, 0, 20, 20),
	Rect2(0, 28, 40, 20), Rect2(48, 28, 20, 20),
	Rect2(0, 52, 20, 20), Rect2(28, 52, 40, 20),
	Rect2(4, 76, 60, 20),
]
## 层级：架子(21) 最下，物品(24) 第二层，架子上(26) 永远在最上面，所有格子物品都被它盖住。
## 容器 z 必须为 0，否则层级累加出错。
const 架位块层级 := [24, 24, 24, 24, 24, 24, 24, 24]

var _架位格: Array[Control] = []
var _架位格层: Control
var _架位高光容器: Control
var _拖拽架位 := -1


func _新建容器(父: Node, 位置: Vector2) -> Control:
	var 容器 := Control.new()
	容器.position = 位置
	容器.mouse_filter = Control.MOUSE_FILTER_IGNORE
	父.add_child(容器)
	return 容器


func _初始化拖拽() -> void:
	_已放容器 = _新建容器(背包面板, Vector2.ZERO)
	_高光容器 = _新建容器(背包面板, 网格原点)
	_箱子已放容器 = _新建容器(箱子背包面板, Vector2.ZERO)
	_箱子高光容器 = _新建容器(箱子背包面板, 箱子网格原点)
	_箱子高光容器.z_index = 2
	_拖拽层 = _新建容器(self, Vector2.ZERO)
	_拖拽层.z_index = 150
	_测试道具容器 = _新建容器(self, Vector2.ZERO)
	_测试道具容器.z_index = 118
	_交易高光容器 = _新建容器(self, Vector2.ZERO)
	_交易高光容器.z_index = 120
	_交易已放容器 = _新建容器(self, Vector2.ZERO)
	_交易已放容器.z_index = 119
	_初始化交易()
	_道具2格层 = _新建容器(self, Vector2.ZERO)
	_道具2格层.z_index = 121
	_道具2高光容器 = _新建容器(self, Vector2.ZERO)
	_道具2高光容器.z_index = 122
	_初始化道具2()
	_抽屉格层 = _新建容器(self, Vector2.ZERO)
	_抽屉格层.z_index = 113
	_抽屉高光容器 = _新建容器(self, Vector2.ZERO)
	_抽屉高光容器.z_index = 114
	_初始化抽屉()
	_初始化可视文字()
	_画位格层 = _新建容器(self, Vector2.ZERO)
	_画位格层.z_index = 22
	_画位高光容器 = _新建容器(self, Vector2.ZERO)
	_画位高光容器.z_index = 23
	_初始化画位()
	_架位格层 = _新建容器(self, Vector2.ZERO)
	# 三层：架子(21) < 物品(24) < 架子上(26)。容器 z 必须为 0，否则层级累加出错
	_架位格层.z_index = 0
	_架位高光容器 = _新建容器(self, Vector2.ZERO)
	_架位高光容器.z_index = 27
	_初始化架位()
	# 测试占位道具：横 2 格、竖 2 格，正式道具素材到位后替换。
	_生成占位道具(Vector2(40, 20), Vector2(160, 212), Color(0.85, 0.8, 0.66))
	_生成占位道具(Vector2(20, 40), Vector2(220, 208), Color(0.62, 0.68, 0.76))
	# 道具图层在 _ready 早段尚不存在，创建完成后补一次当前时段色调。
	_道具图层 = [
		_测试道具容器,
		_交易已放容器,
		_道具2格层,
		_抽屉格层,
		_画位格层,
		_架位格层,
	]
	_刷新门外()


func _生成占位道具(尺寸: Vector2, 位置: Vector2, 颜色: Color) -> void:
	var 道具 := ColorRect.new()
	道具.size = 尺寸
	道具.position = 位置
	道具.color = 颜色
	道具.mouse_filter = Control.MOUSE_FILTER_IGNORE
	# 仅测试占位道具默认允许；正式道具未在道具表标注时一律不允许。
	道具.set_meta("allow_item2", true)
	_测试道具容器.add_child(道具)


func _初始化交易() -> void:
	for 排 in 2:
		for 列 in 交易列数:
			var 格 := _新建容器(_交易已放容器, 交易排原点[排] + Vector2(列 * 交易格边, 0))
			格.size = Vector2.ONE * 交易格边
			格.z_index = 排
			_交易格.append(格)


func _初始化道具2() -> void:
	for 排 in 道具2排原点.size():
		for 列 in 道具2列数:
			var 格 := _新建容器(_道具2格层, 道具2排原点[排] + Vector2(列 * 道具2格边, 0))
			格.size = Vector2.ONE * 道具2格边
			格.z_index = 0 if 排 < 2 else 1
			_道具2格.append(格)


func _初始化抽屉() -> void:
	for 位置 in 抽屉格位置:
		var 格 := _新建容器(_抽屉格层, 位置)
		格.size = 抽屉格尺寸
		_抽屉格.append(格)


func _初始化可视文字() -> void:
	_新建可视文字($可视区域/交易虚线.position, Vector2(64, 28), "交易", 14)
	_新建可视文字($合成点击.position + $合成点击.size / 2.0, $合成点击.size, "合成", 6)
	_新建可视文字($可视区域/道具虚线2.position, Vector2(64, 28), "道具", 14)
	for 格 in _抽屉格:
		_新建可视文字(格.position + 格.size / 2.0, 格.size, "抽屉", 6)


func _新建可视文字(中心: Vector2, 范围: Vector2, 内容: String, 字号: int) -> void:
	var 文字 := Label.new()
	文字.text = 内容
	文字.position = 中心 - 范围 / 2.0
	文字.mouse_filter = Control.MOUSE_FILTER_IGNORE
	文字.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	文字.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	文字.add_theme_font_size_override("font_size", 字号)
	文字.add_theme_color_override("font_color", Color8(22, 11, 1))
	$可视区域/文字.add_child(文字)
	文字.size = 范围


func _初始化画位() -> void:
	# 左片 6 排（y50~170），右片 3 排（y50~110），每排 7 列
	for i in 6:
		_画位排原点.append(Vector2(90, 50 + i * 画位格边))
	for i in 3:
		_画位排原点.append(Vector2(375, 50 + i * 画位格边))
	for 排 in _画位排原点.size():
		for 列 in 画位列数:
			var 格 := _新建容器(_画位格层, _画位排原点[排] + Vector2(列 * 画位格边, 0))
			格.size = Vector2.ONE * 画位格边
			_画位格.append(格)


func _初始化架位() -> void:
	for i in 架位块.size():
		var 块: Rect2 = 架位块[i]
		var 格 := _新建容器(_架位格层, 架位原点 + 块.position)
		格.size = 块.size
		# 红格位的物品在架子框架之上，蓝格位被框架盖
		格.z_index = 架位块层级[i]
		_架位格.append(格)


func _input(event: InputEvent) -> void:
	if _操作被等待阻断():
		return
	if _时段补间 and _时段补间.is_running():
		return
	if 合成页面.visible or 店外页面.visible or 睡觉面板.visible:
		return
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		if event.pressed:
			_开始拖拽(event.position)
		elif _拖拽道具:
			_结束拖拽()
	elif event is InputEventMouseMotion and _拖拽道具:
		_拖拽道具.position = event.position - _拖拽道具.size / 2.0
		_更新高光(event.position)


func _可拖道具() -> Array:
	var 列表: Array = []
	列表.append_array(_测试道具容器.get_children())
	列表.append_array(_已放容器.get_children())
	列表.append_array(_箱子已放容器.get_children())
	for i in range(_道具2格.size() - 1, -1, -1):
		列表.append_array(_道具2格[i].get_children())
	for i in range(_交易格.size() - 1, -1, -1):
		列表.append_array(_交易格[i].get_children())
	for i in range(_画位格.size() - 1, -1, -1):
		列表.append_array(_画位格[i].get_children())
	for 格 in _架位格:
		列表.append_array(格.get_children())
	for 格 in _抽屉格:
		列表.append_array(格.get_children())
	return 列表


func _暂存原占用(道具: ColorRect) -> void:
	_拖拽原区域 = ""
	_拖拽原格.clear()
	for 区域 in ["交易", "道具2", "画"]:
		var 占用: Dictionary = _区域占用(区域)
		for 序号 in 占用:
			if 占用[序号] == 道具:
				_拖拽原区域 = 区域
				_拖拽原格.append(序号)
		if not _拖拽原格.is_empty():
			for 序号 in _拖拽原格:
				占用.erase(序号)
			return


func _还原原占用(道具: ColorRect) -> void:
	if _拖拽原区域.is_empty():
		return
	var 占用: Dictionary = _区域占用(_拖拽原区域)
	for 序号 in _拖拽原格:
		占用[序号] = 道具


func _区域占用(区域: String) -> Dictionary:
	match 区域:
		"交易":
			return _交易占用
		"道具2":
			return _道具2占用
		_:
			return _画位占用


func _开始拖拽(位置: Vector2) -> void:
	if _操作被等待阻断() or _拖拽道具:
		return
	for 道具 in _可拖道具():
		if Rect2(道具.global_position, 道具.size).has_point(位置):
			_拖拽道具 = 道具
			_拖拽原父 = 道具.get_parent()
			_拖拽原位 = 道具.position
			_暂存原占用(道具)
			道具.reparent(_拖拽层, false)
			道具.position = 位置 - 道具.size / 2.0
			_更新高光(位置)
			return


func _更新高光(鼠标: Vector2) -> void:
	_清除高光()
	_拖拽可放 = false
	_拖拽目标区域 = ""
	_拖拽目标格.clear()
	_拖拽锚格 = -1
	_拖拽抽屉格 = -1
	_拖拽箱子格 = Vector2i(-1, -1)
	_拖拽架位 = -1
	if _处理箱子背包(鼠标):
		return
	if _处理画位():
		return
	if _处理架位(鼠标):
		return
	if _处理宽度格("道具2"):
		return
	if _处理宽度格("交易"):
		return
	if 背包面板.visible and 背包面板.get_global_rect().has_point(鼠标):
		# 背包沿用测试规则；抽屉不使用这套占格算法。
		var 宽格 := maxi(1, ceili(_拖拽道具.size.x / 格子边长))
		var 高格 := maxi(1, ceili(_拖拽道具.size.y / 格子边长))
		var 局部: Vector2 = _拖拽道具.position - 背包面板.position - 网格原点
		var 列 := clampi(roundi(局部.x / 格子边长), 0, 网格列 - 宽格)
		var 行 := clampi(roundi(局部.y / 格子边长), 0, 网格行 - 高格)
		_拖拽格列 = Vector2i(列, 行)
		_拖拽可放 = true
		for x in 宽格:
			for y in 高格:
				var 格 := ColorRect.new()
				格.color = Color(1, 1, 1, 0.6)
				格.size = Vector2(格子边长 - 2, 格子边长 - 2)
				格.position = Vector2(列 + x, 行 + y) * 格子边长 + Vector2(1, 1)
				格.mouse_filter = Control.MOUSE_FILTER_IGNORE
				_高光容器.add_child(格)
		return
	_更新抽屉高光(鼠标)


func _处理箱子背包(鼠标: Vector2) -> bool:
	if not 箱子背包面板.visible or not 箱子背包面板.get_global_rect().has_point(鼠标):
		return false
	var 鼠标局部 := 鼠标 - 箱子背包面板.position - 箱子网格原点
	if not Rect2(Vector2.ZERO, Vector2(箱子网格列 * 20, 箱子网格行 * 20)).has_point(鼠标局部):
		return true
	var 宽格 := maxi(1, ceili(_拖拽道具.size.x / 20.0))
	var 高格 := maxi(1, ceili(_拖拽道具.size.y / 20.0))
	if 宽格 > 箱子网格列 or 高格 > 箱子网格行:
		return true
	var 局部 := _拖拽道具.position - 箱子背包面板.position - 箱子网格原点
	var 列 := clampi(roundi(局部.x / 20.0), 0, 箱子网格列 - 宽格)
	var 行 := clampi(roundi(局部.y / 20.0), 0, 箱子网格行 - 高格)
	for x in 宽格:
		for y in 高格:
			if Vector2i(列 + x, 行 + y) == 箱子禁用格:
				return true
	_拖拽可放 = true
	_拖拽箱子格 = Vector2i(列, 行)
	for x in 宽格:
		for y in 高格:
			var 格 := ColorRect.new()
			格.color = Color(1, 1, 1, 0.6)
			格.size = Vector2(18, 18)
			格.position = Vector2(列 + x, 行 + y) * 20.0 + Vector2.ONE
			格.mouse_filter = Control.MOUSE_FILTER_IGNORE
			_箱子高光容器.add_child(格)
	return true


func _处理画位() -> bool:
	# 闭门（装饰层显示）时才能挂画；不是画一律放不上
	if not 装饰层.visible:
		return false
	var 底点 := _拖拽道具.global_position + Vector2(_拖拽道具.size.x / 2.0, _拖拽道具.size.y)
	for 排 in _画位排原点.size():
		var 首格: Control = _画位格[排 * 画位列数]
		var 排矩形 := Rect2(首格.position, Vector2(画位列数 * 画位格边, 画位格边))
		if not 排矩形.has_point(底点):
			continue
		if not _拖拽道具.get_meta("allow_art", false):
			return true
		var 宽格 := maxi(1, ceili(_拖拽道具.size.x / 画位格边))
		if 宽格 > 画位列数:
			return true
		var 列 := clampi(roundi((_拖拽道具.global_position.x - 首格.position.x) / 画位格边), 0, 画位列数 - 宽格)
		var 目标: Array[int] = []
		for 偏移 in 宽格:
			目标.append(排 * 画位列数 + 列 + 偏移)
		for 序号 in 目标:
			if _画位占用.has(序号):
				return true
		_拖拽可放 = true
		_拖拽目标区域 = "画"
		_拖拽目标格 = 目标
		_拖拽锚格 = 排 * 画位列数 + 列
		for 序号 in 目标:
			var 格 := ColorRect.new()
			格.color = Color(1, 1, 1, 0.6)
			格.position = _画位格[序号].position
			格.size = Vector2.ONE * 画位格边
			格.mouse_filter = Control.MOUSE_FILTER_IGNORE
			_画位高光容器.add_child(格)
		return true
	return false


func _处理架位(_鼠标: Vector2) -> bool:
	# 架子没摆出来时不给放；所有道具都只占底边所在格，空格才亮，每块一件
	if not get_node("家具_架子").visible:
		return false
	var 底点 := _拖拽道具.global_position + Vector2(_拖拽道具.size.x / 2.0, _拖拽道具.size.y)
	for i in _架位格.size():
		var 格 := _架位格[i]
		if not Rect2(格.position, 格.size).has_point(底点):
			continue
		if 格.get_child_count() > 0:
			return true
		# 底排（第 7 块，三连通大格）只收标注 allow_shelf_bottom 的特定道具
		if i == 7 and not _拖拽道具.get_meta("allow_shelf_bottom", false):
			return true
		# 高度限制：只有顶排（前 3 块）能摆两格高，二三四排只放一格高
		var 高格 := maxi(1, ceili(_拖拽道具.size.y / 20.0))
		var 允许高 := 2 if i < 3 else 1
		if 高格 > 允许高:
			return true
		# 宽度占格：两格宽的道具必须占两格，一格的位置塞不进
		var 宽格 := maxi(1, ceili(_拖拽道具.size.x / 20.0))
		var 块宽格 := int(格.size.x / 20.0)
		if 宽格 > 块宽格:
			return true
		_拖拽可放 = true
		_拖拽架位 = i
		var 高光 := ColorRect.new()
		高光.color = Color(1, 1, 1, 0.6)
		高光.position = 格.position
		高光.size = 格.size
		高光.mouse_filter = Control.MOUSE_FILTER_IGNORE
		_架位高光容器.add_child(高光)
		return true
	return false


func _处理宽度格(区域: String) -> bool:
	var 格数组: Array[Control] = _交易格 if 区域 == "交易" else _道具2格
	var 占用: Dictionary = _交易占用 if 区域 == "交易" else _道具2占用
	var 列数 := 交易列数 if 区域 == "交易" else 道具2列数
	var 排数 := 2 if 区域 == "交易" else 4
	var 格边 := 交易格边 if 区域 == "交易" else 道具2格边
	var 宽格 := maxi(1, ceili(_拖拽道具.size.x / 格边))
	var 底点 := _拖拽道具.global_position + Vector2(_拖拽道具.size.x / 2.0, _拖拽道具.size.y)
	for 排 in 排数:
		var 首格: Control = 格数组[排 * 列数]
		var 排矩形 := Rect2(首格.position, Vector2(列数 * 格边, 格边))
		if not 排矩形.has_point(底点):
			continue
		if 区域 == "道具2" and not _拖拽道具.get_meta("allow_item2", false):
			return true
		if 宽格 > 列数:
			return true
		var 列 := clampi(roundi((_拖拽道具.global_position.x - 首格.position.x) / 格边), 0, 列数 - 宽格)
		var 目标: Array[int] = []
		for 偏移 in 宽格:
			var 序号: int = 排 * 列数 + 列 + 偏移
			目标.append(序号)
		var 锚格: int = 排 * 列数 + 列
		if 区域 == "道具2" and 排 % 2 == 1:
			# 仅右侧道具区按实际矩形防止跨排重叠，其它区域规则不变。
			var 锚 := 格数组[锚格]
			var 道具位置 := 锚.position + Vector2((宽格 * 格边 - _拖拽道具.size.x) / 2.0, 格边 - _拖拽道具.size.y)
			var 道具矩形 := Rect2(道具位置, _拖拽道具.size)
			for 右排 in [1, 3]:
				for 右列 in 道具2列数:
					var 序号: int = 右排 * 道具2列数 + 右列
					if not 目标.has(序号) and Rect2(格数组[序号].position, Vector2.ONE * 格边).intersects(道具矩形):
						目标.append(序号)
		var 冲突 := false
		for 序号 in 目标:
			if 占用.has(序号):
				冲突 = true
				break
		if 冲突:
			return true
		_拖拽可放 = true
		_拖拽目标区域 = 区域
		_拖拽目标格 = 目标
		_拖拽锚格 = 锚格
		var 高光容器: Control = _交易高光容器 if 区域 == "交易" else _道具2高光容器
		for 序号 in 目标:
			var 格 := ColorRect.new()
			格.color = Color(1, 1, 1, 0.6)
			格.position = 格数组[序号].position
			格.size = Vector2.ONE * 格边
			格.mouse_filter = Control.MOUSE_FILTER_IGNORE
			高光容器.add_child(格)
		return true
	return false


func _更新抽屉高光(鼠标: Vector2) -> void:
	for i in _抽屉格.size():
		var 格 := _抽屉格[i]
		if not Rect2(格.position, 格.size).has_point(鼠标):
			continue
		if 格.get_child_count() > 0 or not _拖拽道具.get_meta("allow_item2", false):
			return
		_拖拽可放 = true
		_拖拽抽屉格 = i
		var 高光 := ColorRect.new()
		高光.color = Color(1, 1, 1, 0.6)
		高光.position = 格.position
		高光.size = 格.size
		高光.mouse_filter = Control.MOUSE_FILTER_IGNORE
		_抽屉高光容器.add_child(高光)
		return


func _结束拖拽() -> void:
	var 道具 := _拖拽道具
	_拖拽道具 = null
	_清除高光()
	var 放置成功 := false
	if _拖拽可放 and _拖拽箱子格.x >= 0:
		道具.reparent(_箱子已放容器, false)
		道具.position = 箱子网格原点 + Vector2(_拖拽箱子格) * 20.0
		放置成功 = true
	elif _拖拽可放 and not _拖拽目标区域.is_empty():
		var 格数组: Array[Control] = _画位格 if _拖拽目标区域 == "画" else (_交易格 if _拖拽目标区域 == "交易" else _道具2格)
		var 占用: Dictionary = _区域占用(_拖拽目标区域)
		var 格边 := 画位格边 if _拖拽目标区域 == "画" else (交易格边 if _拖拽目标区域 == "交易" else 道具2格边)
		var 首格 := 格数组[_拖拽锚格]
		var 宽格 := maxi(1, ceili(道具.size.x / 格边))
		道具.reparent(首格, false)
		道具.position = Vector2((宽格 * 格边 - 道具.size.x) / 2.0, 首格.size.y - 道具.size.y)
		for 序号 in _拖拽目标格:
			占用[序号] = 道具
		放置成功 = true
	elif _拖拽可放 and _拖拽抽屉格 >= 0:
		var 格 := _抽屉格[_拖拽抽屉格]
		道具.reparent(格, false)
		道具.position = Vector2((格.size.x - 道具.size.x) / 2.0, 格.size.y - 道具.size.y)
		放置成功 = true
	elif _拖拽可放 and _拖拽架位 >= 0:
		var 格 := _架位格[_拖拽架位]
		道具.reparent(格, false)
		道具.position = Vector2((格.size.x - 道具.size.x) / 2.0, 格.size.y - 道具.size.y)
		放置成功 = true
	elif _拖拽可放:
		道具.reparent(_已放容器, false)
		道具.position = 网格原点 + Vector2(_拖拽格列) * 格子边长
		放置成功 = true
	if not 放置成功:
		道具.reparent(_拖拽原父, false)
		道具.position = _拖拽原位
		_还原原占用(道具)
	_拖拽可放 = false
	_拖拽目标区域 = ""
	_拖拽目标格.clear()
	_拖拽锚格 = -1
	_拖拽抽屉格 = -1
	_拖拽箱子格 = Vector2i(-1, -1)
	_拖拽架位 = -1
	_拖拽原区域 = ""
	_拖拽原格.clear()


func 完成行动(分钟: int = -1) -> void:
	if _操作被等待阻断():
		return
	var 实际分钟 := 行动耗时分钟 if 分钟 < 0 else maxi(0, 分钟)
	if 实际分钟 <= 0:
		return
	if _时段补间 and _时段补间.is_running():
		return
	TimeState.推进分钟(实际分钟)


func _清除高光() -> void:
	for 格 in _高光容器.get_children():
		_高光容器.remove_child(格)
		格.queue_free()
	for 格 in _箱子高光容器.get_children():
		_箱子高光容器.remove_child(格)
		格.queue_free()
	for 格 in _交易高光容器.get_children():
		_交易高光容器.remove_child(格)
		格.queue_free()
	for 格 in _道具2高光容器.get_children():
		_道具2高光容器.remove_child(格)
		格.queue_free()
	for 格 in _抽屉高光容器.get_children():
		_抽屉高光容器.remove_child(格)
		格.queue_free()
	for 格 in _画位高光容器.get_children():
		_画位高光容器.remove_child(格)
		格.queue_free()
	for 格 in _架位高光容器.get_children():
		_架位高光容器.remove_child(格)
		格.queue_free()
