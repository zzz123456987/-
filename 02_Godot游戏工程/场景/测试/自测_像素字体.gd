extends Node
## 全局清晰字体主题自测：按钮、标签、探索页、合成页、账本与睡觉输入框统一继承。

const 店铺场景 = preload("res://场景/玩法/店铺.tscn")

var _失败 := 0


func _ready() -> void:
	var 店铺: Control = 店铺场景.instantiate()
	add_child(店铺)
	await get_tree().process_frame
	_断言(店铺.theme != null, "店铺根节点使用统一主题")
	var 字体: Font = 店铺.theme.default_font
	_断言(字体 is SystemFont, "默认字体为系统清晰字体资源")
	_断言(字体.font_names.size() > 0 and 字体.font_names[0] == "Microsoft YaHei", "优先使用微软雅黑保证中文清晰")
	_断言(字体.antialiasing == TextServer.FONT_ANTIALIASING_GRAY, "开启灰阶抗锯齿消除像素锯齿")
	_断言(字体.font_weight == 400, "常规字重避免中文笔画粘连")
	_断言(is_equal_approx(字体.oversampling, 2.0), "提高字形采样保证窗口放大后清晰")
	_断言(字体.subpixel_positioning == TextServer.SUBPIXEL_POSITIONING_AUTO, "启用自动子像素定位改善文字边缘")

	var 检查节点: Array[Control] = [
		店铺.get_node("睡觉面板/睡觉时间图/开门输入"),
		店铺.get_node("睡觉面板/睡觉时间图/打烊输入"),
		店铺.get_node("暂停遮罩/主菜单/继续游戏"),
		店铺.get_node("暂停遮罩/操作页/说明"),
		店铺.get_node("等客遮罩/等客菜单/等15分钟"),
		店铺.get_node("等客遮罩/等客菜单/等1小时"),
		店铺.get_node("等客遮罩/等客菜单/提前关门"),
		店铺.店外页面.区域标题,
		店铺.店外页面.搜寻,
		店铺.店外页面.本次收获,
		店铺.合成页面.文字,
		店铺.合成页面.get_node("返回/文字"),
	]
	for 节点 in 检查节点:
		_断言(节点.get_theme_font("font") == 字体, "%s继承统一像素字体" % 节点.name)
		_断言(节点.get_theme_color("font_outline_color") == Color.BLACK, "%s使用黑色描边" % 节点.name)
		_断言(节点.get_theme_constant("outline_size") == 0, "%s不叠加描边" % 节点.name)
	var 账本标题: Label = 店铺.get_node_or_null("账本页面/账本美术/标题")
	_断言(账本标题 != null and 账本标题.get_theme_font("font") == 字体, "账本文字继承统一像素字体")

	var 开门输入: LineEdit = 店铺.get_node("睡觉面板/睡觉时间图/开门输入")
	var 打烊输入: LineEdit = 店铺.get_node("睡觉面板/睡觉时间图/打烊输入")
	开门输入.text = "8"
	打烊输入.text = "20"
	_断言(开门输入.text == "8" and 打烊输入.text == "20", "玩家输入数字原样保留并套用统一字体")

	if _失败 == 0:
		print("像素字体自测通过")
	else:
		push_error("像素字体自测失败：%d 项" % _失败)
	get_tree().quit(0 if _失败 == 0 else 1)


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("PASS  ", 说明)
	else:
		_失败 += 1
		push_error("FAIL  " + 说明)
