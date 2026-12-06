# Polygon Drawing and Containment Application

A C# Windows Forms app for drawing a polygon, checking whether a point lies inside it, and placing a rectangle against one of its edges.

## Features

- Create Polygon: left-click to add vertices, right-click to close the polygon.
- Containment Test: click anywhere on the canvas and a message says whether the point is inside or outside the polygon.
- Place Rectangle: click on or near an edge to place a rectangle against it. The rectangle is centred on the edge, 80% of the edge's length (100 px at most) and 35 px deep, and it always sits on the inside of the edge. A click too far from every edge brings up a message asking you to click closer.
- **Clear**: removes everything from the canvas.

## Running it

You need Windows, plus the .NET SDK or Visual Studio with the ".NET desktop development" workload.

1. Download the code (green **Code** button, then **Download ZIP**) and extract it.
2. Open a terminal in the extracted folder and run `dotnet run`, or open `PolygonApp.csproj` in Visual Studio and press F5.

## How it works

- **Point in polygon**: ray casting. The app counts how many polygon edges a horizontal ray from the point crosses. An odd count means the point is inside. This works for concave polygons as well as convex ones.
- **Rectangle on an edge**: the app finds the edge nearest the click, then builds the rectangle from that edge's direction and the perpendicular pointing into the polygon. That is why the rectangle tilts to match the edge.

The geometry code is in the `Geometry` class in `Program.cs`, kept separate from the form code.
