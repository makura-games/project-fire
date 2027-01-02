import sys
from pathlib import Path


def comment_yml_files(target_dir: Path, prefix: str = "# ") -> None:
    if not target_dir.exists():
        print(f"Директория {target_dir} не найдена, создаём её")
        target_dir.mkdir(parents=True, exist_ok=True)
        return

    if not target_dir.is_dir():
        print(f"Ошибка: {target_dir} не является директорией")
        sys.exit(2)

    changed_count = 0

    for file_path in sorted(target_dir.iterdir()):
        if not file_path.is_file() or file_path.suffix.lower() != ".yml":
            continue

        content = file_path.read_text(encoding="utf-8")
        lines_out = []

        for line in content.splitlines(keepends=True):
            if not line.strip() or line.lstrip().startswith("#"):
                lines_out.append(line)
            else:
                lines_out.append(f"{prefix}{line}")

        new_content = "".join(lines_out)
        if new_content != content:
            file_path.write_text(new_content, encoding="utf-8")
            changed_count += 1

    print(f"Обработка завершена для {target_dir}. Изменено файлов: {changed_count}")


if __name__ == "__main__":
    if "--path" in sys.argv:
        idx = sys.argv.index("--path") + 1
        if idx >= len(sys.argv):
            print("Ошибка: не указан путь после --path")
            sys.exit(2)
        comment_yml_files(Path(sys.argv[idx]).resolve())
    else:
        print("Ошибка: аргумент --path не указан")
        sys.exit(2)
