extends Node
## L3 全局时间状态。autoload 名必须使用 ASCII：TimeState。

signal 时间变化(当前分钟: int)
signal 日期变化(当前天数: int)

const 时间数据 = preload("res://数据/时间表.gd")
const 全天分钟 := 24 * 60

var 当前天数: int = 1
var 当前分钟: int = 时间数据.开门分钟:
	set(value):
		var 新分钟 := posmod(value, 24 * 60)
		if 新分钟 == 当前分钟:
			return
		当前分钟 = 新分钟
		时间变化.emit(当前分钟)


func 推进分钟(分钟: int) -> void:
	var 总分钟 := 当前分钟 + 分钟
	var 新分钟 := posmod(总分钟, 全天分钟)
	var 新天数 := 当前天数 + floori(总分钟 / float(全天分钟))
	if 新天数 == 当前天数:
		当前分钟 = 新分钟
		return
	当前天数 = 新天数
	当前分钟 = 新分钟
	日期变化.emit(当前天数)


func 设置分钟(分钟: int) -> void:
	当前分钟 = 分钟


func 当前时段() -> String:
	for 时段 in 时间数据.时段表:
		if 当前分钟 >= int(时段["开始"]) and 当前分钟 < int(时段["结束"]):
			return str(时段["名字"])
	return "晚上"
