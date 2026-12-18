class_name 每日来客计划
extends RefCounted
## 按天缓存的来客判定；候选与展示修正均由调用方提供。

const 判定组件 = preload("res://组件/判定.gd")

var _候选们: Array
var _骰值: Callable
var _待生效展示修正: Array = []
var _计划日 := -1
var _当日来客: Array = []
var _已触发: Dictionary = {}


func _init(候选们: Array = [], 骰值: Callable = Callable()) -> void:
	_候选们 = 候选们.duplicate(true)
	_骰值 = 骰值


func 设置待生效展示修正(修正们: Array) -> void:
	_待生效展示修正 = 修正们.duplicate()


func 获取待生效展示修正() -> Array:
	return _待生效展示修正.duplicate()


func 获取计划(天数: int) -> Array:
	if 天数 == _计划日:
		return _当日来客.duplicate(true)

	_计划日 = 天数
	_当日来客.clear()
	_已触发.clear()
	for 候选 in _候选们:
		var 来客id := str(候选["id"])
		if not _是ASCII(来客id):
			continue
		var 修正们: Array = _组合修正(候选)
		var 概率: float = 判定组件.最终概率(float(候选["基础概率"]), 1.0, 修正们)
		var 随机数: float = randf() if not _骰值.is_valid() else float(_骰值.call())
		if 判定组件.成功(概率, 随机数):
			_当日来客.append({"id": 来客id, "分钟": int(候选["到访分钟"])})
	return _当日来客.duplicate(true)


func 查询到期(天数: int, 当前分钟: int) -> Array:
	var 到期来客: Array = []
	for 来客 in 获取计划(天数):
		if int(来客["分钟"]) > 当前分钟 or _已触发.get(来客["id"], false):
			continue
		_已触发[来客["id"]] = true
		到期来客.append(来客.duplicate())
	return 到期来客


func _组合修正(候选: Dictionary) -> Array:
	var 修正们: Array = 候选["修正们"].duplicate()
	修正们.append_array(_待生效展示修正)
	return 修正们


func _是ASCII(文本: String) -> bool:
	if 文本.is_empty():
		return false
	for 字节 in 文本.to_utf8_buffer():
		if 字节 == 0 or 字节 > 127:
			return false
	return true
