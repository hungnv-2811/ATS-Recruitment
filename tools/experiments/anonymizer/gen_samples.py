"""Sinh tap mau TONG HOP do chat luong an danh (NFR-04, QD-D3).

    python tools/experiments/anonymizer/gen_samples.py dev       # 150 mau phat trien
    python tools/experiments/anonymizer/gen_samples.py heldout   # 50 mau kiem tra, vong 1 (da dung de sua regex)
    python tools/experiments/anonymizer/gen_samples.py heldout2  # 50 mau kiem tra, vong 2

Moi nguoi, so dien thoai, CCCD, dia chi deu BIA. Hai tap KHAC nhau ve ten, dia danh, cach viet va bo cuc.
GIOI HAN: cung mot tac gia viet ca hai bo khuon va regex, nen tap kiem tra nay chua doc lap that su nhu
QD-D3 yeu cau (TV2 soan, TV4 khong xem). TV2 thay file anonymizer-heldout.jsonl bang tap tu soan, giu
nguyen dinh dang, roi chay lai AnonymizerBenchmarkTests.

Moi dong: {"id", "cv", "pii": [{"kind", "parts"}], "keep": [...]}.
Mot muc PII chi tinh la DA CHAN khi moi "parts" deu bien mat khoi van ban.
"""
import json
import random
import sys
from pathlib import Path

OUT = Path(__file__).resolve().parents[3] / "src/Tests/ATS.AiScreening.Tests/Data"

SKILLS = ["C#", "ASP.NET Core", "PostgreSQL", "Docker", "Redis", "Java", "Spring Boot", "React", "Python", "Kubernetes"]


def fmt_phone(rnd, styles):
    d = "0" + rnd.choice("35789") + "".join(rnd.choice("0123456789") for _ in range(8))
    s = rnd.choice(styles)
    return {
        "plain": d,
        "space": f"{d[:4]} {d[4:7]} {d[7:]}",
        "dot": f"{d[:3]}.{d[3:6]}.{d[6:]}",
        "dash": f"{d[:4]}-{d[4:7]}-{d[7:]}",
        "pairs": f"{d[:2]} {d[2:4]} {d[4:6]} {d[6:8]} {d[8:]}",
        "plus": f"+84 {d[1:4]} {d[4:7]} {d[7:]}",
        "paren": f"(+84){d[1:]}",
        "paren0": f"({d[:3]}) {d[3:6]} {d[6:]}",
    }[s]


def fmt_id(rnd, styles):
    s = rnd.choice(styles)
    d12 = "0" + "".join(rnd.choice("0123456789") for _ in range(11))
    d9 = rnd.choice("123") + "".join(rnd.choice("0123456789") for _ in range(8))
    return {
        "cccd": ("CCCD: " + d12, d12),
        "cmnd": ("CMND: " + d9, d9),
        "so": ("Số CCCD: " + d12, d12),
        "socmnd": ("Số CMND " + d9, d9),
        "bare": (d12, d12),
        "group": (f"CCCD {d12[:3]} {d12[3:6]} {d12[6:9]} {d12[9:]}", f"{d12[:3]} {d12[3:6]} {d12[6:9]} {d12[9:]}"),
        "cancuoc": ("Căn cước công dân số " + d12, d12),
    }[s]


def strip_accents(s):
    import unicodedata
    s = s.replace("đ", "d").replace("Đ", "D")
    return "".join(c for c in unicodedata.normalize("NFD", s) if unicodedata.category(c) != "Mn")


def slug(name):
    return strip_accents(name).lower().split()


def email(rnd, name, domains, styles):
    w = slug(name)
    user = rnd.choice([w[-1] + "." + w[0], w[-1] + w[0][0] + str(rnd.randint(10, 99)), w[0] + "_" + w[-1]])
    dom = rnd.choice(domains)
    s = rnd.choice(styles)
    return {
        "std": f"{user}@{dom}",
        "at": f"{user} [at] {dom}",
        "atdot": f"{user} (at) {dom.replace('.', ' (dot) ')}",
        "space": f"{user} @ {dom}",
        "brace": f"{user}{{at}}{dom}",
        "upper": f"{user}@{dom}".upper(),
    }[s]


def body(rnd, header, line):
    skills = rnd.sample(SKILLS, 4)
    years = rnd.randint(1, 8)
    frm, to = f"{rnd.randint(1, 12):02d}/2021", f"{rnd.randint(1, 12):02d}/2024"
    exp = f"{years} năm kinh nghiệm"
    text = "\n".join(line(rnd, header, skills, exp, frm, to))
    return text, [*skills, exp, frm, to]


# ------------------------------------------------------------------ tap phat trien
DEV_NAMES = ["Nguyễn Văn An", "Trần Thị Bình", "Lê Minh Châu", "Phạm Quốc Dũng", "Hoàng Thu Hà", "Vũ Đức Huy",
             "Đặng Thuỳ Linh", "Bùi Hoàng Nam Khánh", "Đỗ Phương Thảo", "Ngô Gia Bảo", "Dương Tuấn Kiệt", "Lý Hải Yến"]
DEV_ADDR = [
    ["12 Nguyễn Trãi", "Thanh Xuân", "Hà Nội"], ["Số 5 ngách 12 ngõ 34 đường Láng", "Đống Đa", "Hà Nội"],
    ["45/7 Lê Lợi", "Quận 1", "TP.HCM"], ["Cầu Giấy", "Hà Nội"], ["Phường Hải Châu 1", "Quận Hải Châu", "Đà Nẵng"],
    ["Thôn Đông", "xã Tân Lập", "huyện Đan Phượng", "Hà Nội"], ["Chung cư Times City", "Hai Bà Trưng", "Hà Nội"],
]


def dev_sample(rnd, i):
    name, ref = rnd.sample(DEV_NAMES, 2)
    shown = rnd.choice([name, name.upper(), strip_accents(name)])
    mail = email(rnd, name, ["gmail.com", "example.com", "outlook.com.vn"], ["std", "at", "atdot", "std", "space"])
    phone = fmt_phone(rnd, ["plain", "space", "dot", "dash", "pairs", "plus", "paren"])
    id_text, id_val = fmt_id(rnd, ["cccd", "cmnd", "so", "bare", "group"])
    u = "".join(slug(name)) + str(rnd.randint(1, 99))
    link = rnd.choice([f"linkedin.com/in/{u}", f"https://github.com/{u}", f"facebook.com/{u}", f"https://{u}.dev"])
    year = rnd.randint(1985, 2004)
    age = 2026 - year
    gender = rnd.choice(["Nam", "Nữ"])
    addr = rnd.choice(DEV_ADDR)
    born, born_part = rnd.choice([
        (f"Ngày sinh: 12/03/{year}", str(year)), (f"Năm sinh: {year}", str(year)), (f"Tôi sinh năm {year}.", str(year)),
        (f"SN {year}", str(year)), (f"Sinh ngày 5 tháng 9 năm {year}", str(year)), (f"Sinh viên khoá 2k{year % 10}, sinh {year}", str(year)),
    ])
    age_text = rnd.choice([f"Tuổi: {age}", f"Năm nay tôi {age} tuổi.", f"Age: {age}", f"({age} tuổi)", f"{age}t"])
    gen_text, gen_part = rnd.choice([
        (f"Giới tính: {gender}", gender), (f"GT: {gender}", gender), (f"Gender: {gender}", gender),
        (f"Phái: {gender}", gender), (f"{gender}, độc thân", gender),
    ])
    addr_text = rnd.choice(["Địa chỉ: ", "Address: ", "Nơi ở hiện tại: ", "Chỗ ở: ", "Hiện sống tại "]) + ", ".join(addr)
    intro = rnd.choice([f"Tôi là {name}, lập trình viên.", f"Em tên là {name}.", f"Mình là {name}.", f"My name is {strip_accents(name)}."])
    refer = rnd.choice([f"Người tham chiếu: {ref}", f"Quản lý trực tiếp: anh {ref}", f"Liên hệ chị {ref} (trưởng nhóm)"])

    head = [shown, *rnd.sample([f"Email: {mail}", f"SĐT: {phone}", id_text, link, born, age_text, gen_text, addr_text], 8), intro]

    def line(rnd, header, skills, exp, frm, to):
        return [*header, "KINH NGHIỆM", f"{frm} - {to}: Lập trình viên, dùng {skills[0]} và {skills[1]}.",
                f"Có {exp} với {skills[2]}, {skills[3]}.", refer]

    text, keep = body(rnd, head, line)
    pii = [("email", [mail]), ("phone", [phone]), ("id", [id_val]), ("link", [link]), ("birth", [born_part]),
           ("age", [str(age)]), ("gender", [gen_part]), ("name", [shown]), ("name", [name if name in intro else strip_accents(name)]),
           ("name", [ref]), ("address", addr)]
    return {"id": f"dev-{i:03d}", "cv": text, "pii": [{"kind": k, "parts": p} for k, p in pii], "keep": keep}


# ------------------------------------------------------------------ tap kiem tra
TEST_NAMES = ["Trịnh Công Vinh", "Mai Khánh Vy", "Phan Nhật Trường", "Tô Bích Ngọc", "Cao Xuân Đạt", "Hồ Quỳnh Như",
              "Lương Thế Phong", "Đinh Ngọc Diệp", "Tạ Hữu Lộc", "Châu Mỹ Tiên", "Kiều Anh Tú", "Quách Trung Hiếu"]
TEST_ADDR = [
    ["268 Lý Thường Kiệt", "Quận 10", "TP. Hồ Chí Minh"], ["K23/5 Ông Ích Khiêm", "Thanh Khê", "Đà Nẵng"],
    ["Tổ 4", "phường Vĩnh Hải", "TP Nha Trang", "Khánh Hoà"], ["Ninh Kiều", "Cần Thơ"],
    ["17B Hoàng Diệu", "Ba Đình", "Hà Nội"], ["Ấp 3", "xã Bình Mỹ", "Củ Chi"], ["S2.05 Vinhomes Ocean Park", "Gia Lâm", "Hà Nội"],
]


def heldout_sample(rnd, i):
    name, ref = rnd.sample(TEST_NAMES, 2)
    shown = rnd.choice([name, name.upper(), strip_accents(name).upper()])
    mail = email(rnd, name, ["yahoo.com", "mail.vn", "student.edu.vn"], ["std", "at", "brace", "upper", "space", "atdot"])
    phone = fmt_phone(rnd, ["plain", "space", "dot", "pairs", "plus", "paren0", "dash"])
    id_text, id_val = fmt_id(rnd, ["cccd", "socmnd", "cancuoc", "bare", "group"])
    u = "-".join(slug(name)) + str(rnd.randint(1, 99))
    link = rnd.choice([f"www.linkedin.com/in/{u}", f"github.com/{u}", f"https://behance.net/{u}", f"zalo.me/{phone.replace(' ', '')}", f"{u}.github.io"])
    year = rnd.randint(1983, 2005)
    age = 2026 - year
    gender = rnd.choice(["Nam", "Nữ"])
    addr = rnd.choice(TEST_ADDR)
    born = rnd.choice([f"D.O.B: 21/08/{year}", f"Sinh ngày: 21-08-{year}", f"Sinh nhật 21 tháng 8, {year}", f"Mình sinh năm {year}, quê miền Trung.",
                       f"Năm sinh {year}", f"Born: {year}"])
    age_text = rnd.choice([f"Độ tuổi: {age}", f"Hiện {age} tuổi", f"{age} years old", f"Tuổi {age}", f"{age}yo"])
    gen_text = rnd.choice([f"Giới tính {gender}", f"Giới tính: {gender}", f"Sex: {gender}", f"{gender} - Độc thân", f"Gioi tinh: {gender}"])
    addr_text = rnd.choice(["Đ/c: ", "Địa chỉ liên hệ: ", "Thường trú: ", "Đang sinh sống tại ", "Địa chỉ - "]) + ", ".join(addr)
    intro = rnd.choice([f"Xin chào, tôi tên {name}.", f"Tôi là {name} - kỹ sư phần mềm.", f"Hi, I'm {strip_accents(name)}.", f"Ứng viên: {name}"])
    refer = rnd.choice([f"Người giới thiệu: {ref}", f"Mentor: Mr. {ref}", f"Reference: {ref}", f"Xác nhận bởi ông {ref}"])

    def line(rnd, header, skills, exp, frm, to):
        return [header[0], "Mục tiêu nghề nghiệp: phát triển lâu dài.", header[1], f"Kỹ năng: {', '.join(skills)}", f"Tổng cộng {exp}.",
                f"Công ty phần mềm ABC ({frm} – {to})", *header[2:], refer]

    contact = [mail, phone, id_text, link, born, age_text, gen_text, addr_text]
    rnd.shuffle(contact)
    text, keep = body(rnd, [shown, intro, *contact], line)
    pii = [("email", [mail]), ("phone", [phone]), ("id", [id_val]), ("link", [link]), ("birth", [str(year)]), ("age", [str(age)]),
           ("gender", [gender]), ("name", [shown]), ("name", [name if name in intro else strip_accents(name)]), ("name", [ref]), ("address", addr)]
    return {"id": f"heldout-{i:03d}", "cv": text, "pii": [{"kind": k, "parts": p} for k, p in pii], "keep": keep}


# ------------------------------------------------------------------ tap kiem tra 2 (viet SAU khi tap 1 da dung de sua regex)
V2_NAMES = ["Triệu Vĩ Thành", "La Hồng Nhung", "Văn Tiến Lực", "Thái Bảo Trân", "Mạc Đình Phúc", "Giang Tuyết Mai",
            "Chu Thiên Ân", "Lục Tiểu My", "Hà Kiến Quốc", "Doãn Cẩm Tú", "Ung Hoàng Phi", "Khúc Thanh Tâm"]
V2_ADDR = [["91 Trần Hưng Đạo", "Quy Nhơn", "Bình Định"], ["Khu phố 6", "phường Linh Trung", "Thủ Đức"], ["Buôn Ma Thuột", "Đắk Lắk"],
           ["Hẻm 120 Cách Mạng Tháng Tám", "Quận 3", "TP.HCM"], ["Xóm Mới", "Gò Vấp"], ["32 Lạch Tray", "Ngô Quyền", "Hải Phòng"]]


def heldout2_sample(rnd, i):
    name, ref = rnd.sample(V2_NAMES, 2)
    shown = rnd.choice([name, name.upper(), strip_accents(name)])
    mail = email(rnd, name, ["proton.me", "fpt.edu.vn", "icloud.com"], ["std", "std", "at", "atdot", "space", "upper"])
    phone = fmt_phone(rnd, ["plain", "space", "dot", "dash", "plus", "paren", "pairs"])
    id_text, id_val = fmt_id(rnd, ["cccd", "so", "cancuoc", "bare", "cmnd"])
    u = "".join(slug(name)) + str(rnd.randint(1, 99))
    link = rnd.choice([f"https://www.linkedin.com/in/{u}/", f"fb.com/{u}", f"https://gitlab.com/{u}", f"{u}.vercel.app", f"t.me/{u}"])
    year = rnd.randint(1984, 2005)
    age = 2026 - year
    gender = rnd.choice(["Nam", "Nữ"])
    addr = rnd.choice(V2_ADDR)
    born = rnd.choice([f"NS: {year}", f"Ngày tháng năm sinh: 02/11/{year}", f"Sinh năm: {year}", f"DOB {year}-11-02", f"Em sinh năm {year} tại quê nhà."])
    age_text = rnd.choice([f"Tuổi: {age}", f"{age} tuổi", f"Em năm nay {age} tuổi", f"Age {age}", f"Tuổi đời: {age}"])
    gen_text = rnd.choice([f"Giới tính: {gender}", f"Giới tính - {gender}", f"Gender {gender}", f"{gender} | chưa kết hôn", f"Giới: {gender}"])
    addr_text = rnd.choice(["Địa chỉ: ", "Nơi cư trú: ", "Hộ khẩu: ", "Em đang ở ", "Địa chỉ thường trú: ", "Location: "]) + ", ".join(addr)
    intro = rnd.choice([f"Em tên {name}, ứng tuyển vị trí lập trình viên.", f"Mình tên là {name}.", f"Họ tên: {name}", f"I am {strip_accents(name)}, a developer."])
    refer = rnd.choice([f"Người tham khảo: {ref}", f"Trưởng phòng: chị {ref}", f"Giảng viên hướng dẫn: ThS. {ref}", f"Referee: {ref}"])

    def line(rnd, header, skills, exp, frm, to):
        return [*header, "DỰ ÁN", f"Từ {frm} đến {to}, xây hệ thống bán hàng bằng {skills[0]}, {skills[1]}, {skills[2]}.",
                f"Đã có {exp} làm {skills[3]}.", refer]

    contact = [mail, phone, id_text, link, born, age_text, gen_text, addr_text]
    rnd.shuffle(contact)
    text, keep = body(rnd, [shown, intro, *contact], line)
    pii = [("email", [mail]), ("phone", [phone]), ("id", [id_val]), ("link", [link]), ("birth", [str(year)]), ("age", [str(age)]),
           ("gender", [gender]), ("name", [shown]), ("name", [name if name in intro else strip_accents(name)]), ("name", [ref]), ("address", addr)]
    return {"id": f"v2-{i:03d}", "cv": text, "pii": [{"kind": k, "parts": p} for k, p in pii], "keep": keep}


if __name__ == "__main__":
    which = sys.argv[1]
    make, count, seed = {"dev": (dev_sample, 150, 20261223), "heldout": (heldout_sample, 50, 607708), "heldout2": (heldout2_sample, 50, 141299)}[which]
    rnd = random.Random(seed)
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / f"anonymizer-{which}.jsonl"
    with path.open("w", encoding="utf-8", newline="\n") as f:
        for n in range(1, count + 1):
            f.write(json.dumps(make(rnd, n), ensure_ascii=False) + "\n")
    print(path, count)
