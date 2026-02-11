#!/usr/bin/env python3
"""
Generate special effect sprites for Mamie Cuisine
Creates Tornade (spiral) and Explosion (burst) effects
"""

from PIL import Image, ImageDraw
import math

def create_tornade_sprite(size=256, output_path="Special_Tornade.png"):
    """
    Create a purple tornado/spiral effect sprite
    Color: #9B59B6 (purple)
    """
    # Create image with transparent background
    img = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    center_x, center_y = size // 2, size // 2

    # Purple color from palette
    purple = (155, 89, 182, 255)  # #9B59B6
    purple_light = (174, 120, 200, 255)
    purple_dark = (125, 60, 152, 255)

    # Draw spiral using multiple curved arcs
    num_spirals = 5
    max_radius = size * 0.45

    for spiral in range(num_spirals):
        points = []
        num_points = 100

        for i in range(num_points):
            angle = (i / num_points) * math.pi * 4  # 2 full rotations
            radius = (i / num_points) * max_radius

            # Offset each spiral
            angle_offset = (spiral / num_spirals) * 2 * math.pi

            x = center_x + radius * math.cos(angle + angle_offset)
            y = center_y + radius * math.sin(angle + angle_offset)
            points.append((x, y))

        # Draw the spiral arm with varying width
        for i in range(len(points) - 1):
            width = int(8 + (i / len(points)) * 12)  # Width increases outward
            alpha = int(200 - (i / len(points)) * 100)  # Fade out

            color = (purple[0], purple[1], purple[2], alpha)
            draw.line([points[i], points[i + 1]], fill=color, width=width)

    # Draw center glow
    for r in range(30, 5, -2):
        alpha = int(150 * (r / 30))
        draw.ellipse(
            [center_x - r, center_y - r, center_x + r, center_y + r],
            fill=(purple_light[0], purple_light[1], purple_light[2], alpha)
        )

    # Add some motion blur circles
    for i in range(8):
        angle = (i / 8) * 2 * math.pi
        dist = max_radius * 0.7
        x = center_x + dist * math.cos(angle)
        y = center_y + dist * math.sin(angle)

        for r in range(15, 5, -2):
            alpha = int(100 * (r / 15))
            draw.ellipse(
                [x - r, y - r, x + r, y + r],
                fill=(purple_dark[0], purple_dark[1], purple_dark[2], alpha)
            )

    img.save(output_path)
    print(f"Created {output_path} (256x256 PNG)")

def create_explosion_sprite(size=256, output_path="Special_Explosion.png"):
    """
    Create an orange star burst/explosion effect sprite
    Color: #E67E22 (wax orange)
    """
    # Create image with transparent background
    img = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    center_x, center_y = size // 2, size // 2

    # Orange color from palette
    orange = (230, 126, 34, 255)  # #E67E22
    orange_light = (255, 160, 80, 255)
    orange_dark = (200, 100, 20, 255)
    yellow = (255, 200, 50, 255)

    # Draw star burst rays
    num_rays = 16
    max_length = size * 0.48

    for i in range(num_rays):
        angle = (i / num_rays) * 2 * math.pi

        # Alternate between long and short rays
        length = max_length if i % 2 == 0 else max_length * 0.7

        # Calculate ray endpoints
        outer_x = center_x + length * math.cos(angle)
        outer_y = center_y + length * math.sin(angle)

        # Ray spread angle
        spread = 0.15
        left_angle = angle - spread
        right_angle = angle + spread

        # Create triangular ray
        inner_radius = size * 0.15
        left_x = center_x + inner_radius * math.cos(left_angle)
        left_y = center_y + inner_radius * math.sin(left_angle)
        right_x = center_x + inner_radius * math.cos(right_angle)
        right_y = center_y + inner_radius * math.sin(right_angle)

        # Draw ray with gradient effect (multiple layers)
        ray_color = orange if i % 2 == 0 else orange_light
        draw.polygon(
            [(left_x, left_y), (outer_x, outer_y), (right_x, right_y)],
            fill=ray_color
        )

    # Add secondary smaller rays
    for i in range(num_rays * 2):
        angle = (i / (num_rays * 2)) * 2 * math.pi
        length = max_length * 0.5

        outer_x = center_x + length * math.cos(angle)
        outer_y = center_y + length * math.sin(angle)

        spread = 0.08
        left_angle = angle - spread
        right_angle = angle + spread

        inner_radius = size * 0.15
        left_x = center_x + inner_radius * math.cos(left_angle)
        left_y = center_y + inner_radius * math.sin(left_angle)
        right_x = center_x + inner_radius * math.cos(right_angle)
        right_y = center_y + inner_radius * math.sin(right_angle)

        draw.polygon(
            [(left_x, left_y), (outer_x, outer_y), (right_x, right_y)],
            fill=(orange_dark[0], orange_dark[1], orange_dark[2], 180)
        )

    # Draw center core with glow
    for r in range(50, 5, -3):
        alpha = int(255 * (r / 50))
        if r > 30:
            color = (yellow[0], yellow[1], yellow[2], alpha)
        elif r > 15:
            color = (orange_light[0], orange_light[1], orange_light[2], alpha)
        else:
            color = (255, 255, 255, alpha)

        draw.ellipse(
            [center_x - r, center_y - r, center_x + r, center_y + r],
            fill=color
        )

    # Add outer glow particles
    for i in range(12):
        angle = (i / 12) * 2 * math.pi
        dist = max_length * 0.85
        x = center_x + dist * math.cos(angle)
        y = center_y + dist * math.sin(angle)

        for r in range(12, 4, -2):
            alpha = int(150 * (r / 12))
            draw.ellipse(
                [x - r, y - r, x + r, y + r],
                fill=(yellow[0], yellow[1], yellow[2], alpha)
            )

    img.save(output_path)
    print(f"Created {output_path} (256x256 PNG)")

if __name__ == "__main__":
    # Generate both sprites
    tornade_path = "/Users/arnaudkossea/development/Mamie cuisine/mamie cuisine/mamie cuisine/Assets/_Project/Sprites/Tiles/Specials/Special_Tornade.png"
    explosion_path = "/Users/arnaudkossea/development/Mamie cuisine/mamie cuisine/mamie cuisine/Assets/_Project/Sprites/Tiles/Specials/Special_Explosion.png"

    create_tornade_sprite(output_path=tornade_path)
    create_explosion_sprite(output_path=explosion_path)

    print("\nAll special effect sprites generated successfully!")
    print("Unity will auto-import with ASTC 6x6 compression via SpriteImportProcessor.cs")
