import math

from area_units import to_hectares


def convert_area(value):
    if value is None or isinstance(value, bool):
        raise ValueError("面积必须是非负数")
    area = float(value)
    if not math.isfinite(area) or area < 0:
        raise ValueError("面积必须是非负数")
    return {"hectares": to_hectares(area), "unit": "ha"}
