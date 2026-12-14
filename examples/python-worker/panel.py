from geopreviewer import Plugin
from algorithms.area import convert_area

panel = Plugin()


@panel.tool("hectares")
def hectares(request):
    return convert_area(request.values["square_meters"])


if __name__ == "__main__":
    panel.run_panel()
