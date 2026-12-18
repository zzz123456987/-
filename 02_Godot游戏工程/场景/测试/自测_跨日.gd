extends Node
## 全局日期推进的无头自测。

var _失败数 := 0
var _日期快照: Array = []
var _时间快照: Array = []


func _ready() -> void:
	TimeState.日期变化.connect(_记录日期变化)
	TimeState.时间变化.connect(_记录时间变化)
	_断言(TimeState.当前天数 == 1, "初始日期应为第 1 天")

	_准备(1, 23 * 60 + 59)
	TimeState.推进分钟(1)
	_断言(TimeState.当前天数 == 2 and TimeState.当前分钟 == 0, "23:59 推进 1 分钟应进入次日 00:00")
	_断言(_日期快照.size() == 1, "跨日应发出一次日期变化")
	_断言(_日期快照[0] == {"天数": 2, "当前天数": 2, "分钟": 0}, "日期信号读取到的天数和分钟均应已更新")
	_断言(_时间快照.size() == 1 and _时间快照[0]["当前天数"] == 2, "时间信号也应读取到更新后的天数")

	_准备(2, 8 * 60)
	TimeState.推进分钟(24 * 60)
	_断言(TimeState.当前天数 == 3 and TimeState.当前分钟 == 8 * 60, "一次推进整天应只增加一天且分钟不变")
	_断言(_日期快照.size() == 1 and _时间快照.is_empty(), "分钟不变时仍发日期变化且不重发时间变化")

	_准备(4, 12 * 60)
	TimeState.推进分钟(3 * 24 * 60 + 30)
	_断言(TimeState.当前天数 == 7 and TimeState.当前分钟 == 12 * 60 + 30, "一次跨多天应按实际跨度累计日期")
	_断言(_日期快照 == [{"天数": 7, "当前天数": 7, "分钟": 750}], "跨多天信号应携带最终日期和分钟")

	_准备(9, 23 * 60 + 59)
	TimeState.设置分钟(24 * 60 + 5)
	_断言(TimeState.当前天数 == 9 and TimeState.当前分钟 == 5, "设置分钟只校准时钟，不应跨日")
	_断言(_日期快照.is_empty(), "设置分钟不应发出日期变化")

	TimeState.日期变化.disconnect(_记录日期变化)
	TimeState.时间变化.disconnect(_记录时间变化)
	if _失败数 == 0:
		print("跨日自测通过")
		get_tree().quit(0)
	else:
		push_error("跨日自测失败：%d 项未通过" % _失败数)
		get_tree().quit(1)


func _准备(天数: int, 分钟: int) -> void:
	TimeState.当前天数 = 天数
	TimeState.设置分钟(分钟)
	_日期快照.clear()
	_时间快照.clear()


func _记录日期变化(天数: int) -> void:
	_日期快照.append({"天数": 天数, "当前天数": TimeState.当前天数, "分钟": TimeState.当前分钟})


func _记录时间变化(分钟: int) -> void:
	_时间快照.append({"分钟": 分钟, "当前天数": TimeState.当前天数})


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("  [通过] %s" % 说明)
	else:
		_失败数 += 1
		push_error("  [失败] %s" % 说明)
