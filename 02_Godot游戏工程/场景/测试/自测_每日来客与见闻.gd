extends Node
## 每日来客计划与见闻状态的无头自测；只使用独立 ASCII 测试数据。

const 来客计划组件 = preload("res://组件/每日来客计划.gd")
const 见闻状态脚本 = preload("res://单例/见闻状态.gd")
const 测试存档路径 := "res://.godot/test_daily_knowledge_scope.dat"

var _失败数 := 0


func _ready() -> void:
	_测试每日来客()
	_测试见闻()
	if _失败数 == 0:
		print("每日来客与见闻自测通过")
		get_tree().quit(0)
	else:
		push_error("每日来客与见闻自测失败：%d 项未通过" % _失败数)
		get_tree().quit(1)


func _测试每日来客() -> void:
	var 候选们 := [
		{"id": "test_alpha", "基础概率": 0.5, "修正们": [], "到访分钟": 600},
		{"id": "test_beta", "基础概率": 0.5, "修正们": [], "到访分钟": 660},
		{"id": "test_gamma", "基础概率": 0.25, "修正们": [0.25], "到访分钟": 720},
	]
	var 骰序列: Array = [0.49, 0.50, 0.10]
	var 骰次: Array = [0]
	var 骰值 := func() -> float:
		var 索引: int = 骰次[0]
		骰次[0] += 1
		return float(骰序列[索引])
	var 计划 = 来客计划组件.new(候选们, 骰值)
	var 首日: Array = 计划.获取计划(1)
	_断言(骰次[0] == 3, "每位候选每天应独立掷骰一次")
	_断言(首日 == [{"id": "test_alpha", "分钟": 600}, {"id": "test_gamma", "分钟": 720}], "固定骰值应按各自最终概率决定来客")
	_断言(首日.all(func(来客): return 来客.size() == 2 and 来客.has("id") and 来客.has("分钟")), "计划输出应只含 ASCII id 与分钟")
	_断言(计划.获取计划(1) == 首日 and 骰次[0] == 3, "同一天成功和失败判定均应缓存且不重抽")

	_断言(计划.查询到期(1, 599).is_empty(), "到访分钟前不应触发来客")
	_断言(计划.查询到期(1, 600) == [{"id": "test_alpha", "分钟": 600}], "到访时应返回对应来客")
	_断言(计划.查询到期(1, 600).is_empty(), "同一到期来客不应重复触发")
	_断言(计划.查询到期(1, 720) == [{"id": "test_gamma", "分钟": 720}], "较晚到访者应在其分钟触发")
	_断言(计划.查询到期(1, 720).is_empty(), "后续查询仍不应重复触发")

	计划.设置待生效展示修正([0.2])
	_断言(计划.获取待生效展示修正() == [0.2], "待生效展示修正应可查询")
	_断言(计划.获取计划(1) == 首日 and 骰次[0] == 3, "当天修改展示修正不应影响缓存")
	骰序列.append_array([0.69, 0.69, 0.69])
	var 次日: Array = 计划.获取计划(2)
	_断言(骰次[0] == 6 and 次日.size() == 3, "生成次日计划时才应用展示修正并重新独立判定")
	_断言(次日.any(func(来客): return 来客["id"] == "test_beta"), "次日展示修正应使原失败候选按新概率判定")
	计划.设置待生效展示修正([-1.0])
	_断言(计划.获取计划(2) == 次日 and 骰次[0] == 6, "次日缓存同样不受后续修改影响")
	_断言(计划.查询到期(2, 720).size() == 3, "新的一天应重新记录到期触发")
	_断言(计划.查询到期(2, 720).is_empty(), "新的一天内到期仍只触发一次")

	var 空计划 = 来客计划组件.new()
	_断言(空计划.获取计划(1).is_empty(), "未注入候选时不得编造来客")


func _测试见闻() -> void:
	_清理测试存档()
	var 甲 = 见闻状态脚本.new()
	甲.存档路径 = 测试存档路径
	_断言(甲.记录("test_npc_a", "背景", "origin_a"), "首次记录背景应成功")
	_断言(not 甲.记录("test_npc_a", "背景", "origin_a"), "重复记录应幂等")
	_断言(甲.已知("test_npc_a", "背景", "origin_a"), "已记录见闻应可判知")
	甲.记录("test_npc_a", "秘密", "secret_a")
	甲.记录("test_npc_b", "背景", "origin_b")
	_断言(甲.查询("test_npc_a", "背景") == ["origin_a"], "同 NPC 不同类别应隔离")
	_断言(甲.查询("test_npc_b", "背景") == ["origin_b"], "不同 NPC 的见闻应隔离")
	_断言(not 甲.已知("test_npc_b", "背景", "origin_a"), "不得把其他 NPC 的见闻判为已知")
	_断言(甲.保存(), "见闻应保存到独立测试路径")
	_断言(甲.保存(), "再次保存应可替换已有测试存档")

	var 乙 = 见闻状态脚本.new()
	乙.存档路径 = 测试存档路径
	_断言(乙.读取(), "有效版本化见闻存档应可读取")
	_断言(乙.查询("test_npc_a", "背景") == ["origin_a"] and 乙.已知("test_npc_a", "秘密", "secret_a"), "重载后背景与秘密均应保留")
	_断言(not 乙.记录("test_npc_a", "背景", "origin_a"), "重载后的重复记录仍应幂等")

	var 文件 := FileAccess.open(测试存档路径, FileAccess.WRITE)
	文件.store_string("invalid_test_data")
	文件.close()
	_断言(not 乙.读取(), "损坏存档应校验失败")
	_断言(乙.已知("test_npc_a", "背景", "origin_a"), "读取失败不应破坏内存中的见闻")
	甲.free()
	乙.free()
	_清理测试存档()
	_断言(not FileAccess.file_exists(测试存档路径) and not FileAccess.file_exists(测试存档路径 + ".tmp"), "测试后应清理测试存档与临时文件")


func _清理测试存档() -> void:
	for 路径 in [测试存档路径, 测试存档路径 + ".tmp"]:
		if FileAccess.file_exists(路径):
			DirAccess.remove_absolute(路径)


func _断言(条件: bool, 说明: String) -> void:
	if 条件:
		print("  [通过] %s" % 说明)
	else:
		_失败数 += 1
		push_error("  [失败] %s" % 说明)
