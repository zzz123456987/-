extends Node
## 探索区域背景登记自测：三区域四层贴图是否齐全、均为 640×360，隐藏层是否为第四层。

const 区域数据 = preload("res://数据/探索区域表.gd")

var _失败 := 0


func _ready() -> void:
	_断言(区域数据.区域表.size() == 4, "区域表应记录四个探索区域")
	for 区域名 in ["洞穴", "高山", "海洋"]:
		_校验区域(区域名, true)
	_校验区域("垃圾场", false)
	if _失败 == 0:
		print("探索背景自测通过")
	else:
		push_error("探索背景自测失败：%d 项" % _失败)
	get_tree().quit(0 if _失败 == 0 else 1)


func _校验区域(区域名: String, 就绪: bool) -> void:
	var 区域: Dictionary = 区域数据.区域表.get(区域名, {})
	_断言(not 区域.is_empty(), "%s应存在于区域表" % 区域名)
	_断言(区域.get("就绪", false) == 就绪, "%s就绪状态应为%s" % [区域名, str(就绪)])
	var 层级: Array = 区域.get("层级", [])
	_断言(层级.size() == 4, "%s应记录四层" % 区域名)
	if 层级.size() != 4:
		return
	for i in 层级.size():
		var 层: Dictionary = 层级[i]
		var 应为隐藏: bool = i == 3
		_断言(层.get("隐藏", false) == 应为隐藏, "%s第%d层隐藏标记应为%s" % [区域名, i + 1, str(应为隐藏)])
		if not 就绪:
			continue
		var 路径: String = 层.get("贴图", "")
		_断言(not 路径.is_empty(), "%s第%d层应有贴图路径" % [区域名, i + 1])
		var 图: Texture2D = load(路径)
		_断言(图 != null, "%s第%d层贴图应能加载" % [区域名, i + 1])
		if 图:
			_断言(图.get_width() == 640 and 图.get_height() == 360, "%s第%d层贴图应为640×360" % [区域名, i + 1])


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("PASS  ", 说明)
	else:
		_失败 += 1
		push_error("FAIL  " + 说明)
