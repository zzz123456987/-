extends Node
## 全局见闻状态。autoload 名必须使用 ASCII：KnowledgeState。

const 存档版本 := 1
const 类别们: Array[String] = ["背景", "秘密", "往事"]

var 存档路径 := "user://见闻.dat"
var _见闻: Dictionary = {}


func 记录(npc_id: String, 类别: String, 内容: String) -> bool:
	if not 类别 in 类别们:
		return false
	if not _见闻.has(npc_id):
		_见闻[npc_id] = {}
	if not _见闻[npc_id].has(类别):
		_见闻[npc_id][类别] = []
	var 条目们: Array = _见闻[npc_id][类别]
	if 内容 in 条目们:
		return false
	条目们.append(内容)
	return true


func 已知(npc_id: String, 类别: String, 内容: String) -> bool:
	return 内容 in 查询(npc_id, 类别)


func 查询(npc_id: String, 类别: String) -> Array:
	if not 类别 in 类别们:
		return []
	return _见闻.get(npc_id, {}).get(类别, []).duplicate()


func 保存() -> bool:
	var 目录 := 存档路径.get_base_dir()
	if not DirAccess.dir_exists_absolute(目录):
		if DirAccess.make_dir_recursive_absolute(目录) != OK:
			return false
	var 临时路径 := 存档路径 + ".tmp"
	var 内容 := JSON.stringify({"version": 存档版本, "knowledge": _见闻})
	var 文件 := FileAccess.open(临时路径, FileAccess.WRITE)
	if 文件 == null:
		return false
	文件.store_string(内容)
	文件.flush()
	文件.close()
	if DirAccess.rename_absolute(临时路径, 存档路径) == OK:
		return true

	# 平台不允许替换现有文件时，退回完整写入，并清理临时文件。
	var 目标 := FileAccess.open(存档路径, FileAccess.WRITE)
	if 目标 == null:
		DirAccess.remove_absolute(临时路径)
		return false
	目标.store_string(内容)
	目标.flush()
	目标.close()
	DirAccess.remove_absolute(临时路径)
	return true


func 读取() -> bool:
	if not FileAccess.file_exists(存档路径):
		return false
	var 解析器 := JSON.new()
	if 解析器.parse(FileAccess.get_file_as_string(存档路径)) != OK:
		return false
	var 数据: Variant = 解析器.data
	if not _存档有效(数据):
		return false
	_见闻 = (数据["knowledge"] as Dictionary).duplicate(true)
	return true


func _存档有效(数据: Variant) -> bool:
	if typeof(数据) != TYPE_DICTIONARY:
		return false
	var 版本: Variant = 数据.get("version")
	if (typeof(版本) != TYPE_INT and typeof(版本) != TYPE_FLOAT) or 版本 != 存档版本:
		return false
	var 知识: Variant = 数据.get("knowledge")
	if typeof(知识) != TYPE_DICTIONARY:
		return false
	for npc_id in 知识:
		if typeof(npc_id) != TYPE_STRING or typeof(知识[npc_id]) != TYPE_DICTIONARY:
			return false
		for 类别 in 知识[npc_id]:
			if not 类别 in 类别们 or typeof(知识[npc_id][类别]) != TYPE_ARRAY:
				return false
			var 已见内容: Dictionary = {}
			for 内容 in 知识[npc_id][类别]:
				if typeof(内容) != TYPE_STRING or 已见内容.has(内容):
					return false
				已见内容[内容] = true
	return true
